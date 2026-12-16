using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ModLoader;
using UnifiedStorage.Common.Game;

namespace UnifiedStorage.Common.Net;

/// <summary>A player who joined a world: asks the host for storage changes and receives snapshots of the network they have open.</summary>
public static class StorageNetClient
{
    sealed class Pending
    {
        public Action<bool, string, BinaryReader> OnReply;
        public Action<ResolvedNetwork> OnSnapshot;
        public long Deadline;
    }

    sealed class Chunks
    {
        public int Req, Got;
        public byte[][] Parts;
    }

    const long TimeoutMs = 20000;

    static readonly Dictionary<int, Pending> pending = new();
    static readonly Dictionary<int, Chunks> chunks = new();
    static int nextId = 1;
    static ResolvedNetwork pushed;

    static Mod Owner => ModContent.GetInstance<UnifiedStorage>();

    public static void Reset()
    {
        pending.Clear();
        chunks.Clear();
        pushed = null;
    }

    /// <summary>Sends a request. <paramref name="onReply"/> runs with the host's answer (its reader is positioned after the text); a snapshot answer goes to <paramref name="onSnapshot"/>.</summary>
    public static void Request(Msg type, Action<BinaryWriter> body, Action<bool, string, BinaryReader> onReply, Action<ResolvedNetwork> onSnapshot = null)
    {
        int id = nextId++;
        if (nextId <= 0) nextId = 1;
        pending[id] = new Pending { OnReply = onReply, OnSnapshot = onSnapshot, Deadline = Environment.TickCount64 + TimeoutMs };
        Send(type, id, body);
    }

    /// <summary>Sends something that has no answer.</summary>
    public static void Notify(Msg type, Action<BinaryWriter> body = null) => Send(type, 0, body);

    static void Send(Msg type, int id, Action<BinaryWriter> body)
    {
        ModPacket p = Owner.GetPacket();
        p.Write((byte)type);
        p.Write(id);
        body?.Invoke(p);
        p.Send();
    }

    public static void Handle(Msg type, BinaryReader r)
    {
        if (type == Msg.Reply)
        {
            int id = r.ReadInt32();
            bool ok = r.ReadBoolean();
            string text = r.ReadString();
            if (pending.Remove(id, out Pending p)) p.OnReply?.Invoke(ok, text, r);
        }
        else if (type == Msg.Snapshot) ReceiveChunk(r);
    }

    static void ReceiveChunk(BinaryReader r)
    {
        int req = r.ReadInt32(), id = r.ReadInt32(), index = r.ReadInt32(), count = r.ReadInt32(), len = r.ReadInt32();
        byte[] bytes = r.ReadBytes(len);
        if (count <= 0 || count > 4096 || index < 0 || index >= count) return;

        if (!chunks.TryGetValue(id, out Chunks set))
        {
            if (chunks.Count > 6) chunks.Clear();
            chunks[id] = set = new Chunks { Req = req, Parts = new byte[count][] };
        }
        if (index >= set.Parts.Length) return;
        if (set.Parts[index] == null) { set.Parts[index] = bytes; set.Got++; }
        if (set.Got < set.Parts.Length) return;
        chunks.Remove(id);

        ResolvedNetwork net;
        try
        {
            using var all = new MemoryStream();
            foreach (byte[] part in set.Parts) all.Write(part, 0, part.Length);
            all.Position = 0;
            using var reader = new BinaryReader(all);
            net = Snapshot.Read(reader);
        }
        catch (Exception e)
        {
            Log.Info("net: bad storage snapshot: " + e.Message);
            if (set.Req != 0 && pending.Remove(set.Req, out Pending bad)) bad.OnReply?.Invoke(false, "The host sent storage data this copy cannot read.", null);
            return;
        }

        if (set.Req != 0 && pending.Remove(set.Req, out Pending p)) p.OnSnapshot?.Invoke(net);
        else if (set.Req == 0) pushed = net;
    }

    /// <summary>The newest snapshot the host pushed since the last call.</summary>
    public static bool TakePushed(out ResolvedNetwork net)
    {
        net = pushed;
        pushed = null;
        return net != null;
    }

    /// <summary>Fails requests the host never answered.</summary>
    public static void Tick()
    {
        if (pending.Count == 0) return;
        long now = Environment.TickCount64;
        List<int> expired = null;
        foreach (var kv in pending)
            if (kv.Value.Deadline < now) (expired ??= new List<int>()).Add(kv.Key);
        if (expired == null) return;
        foreach (int id in expired)
        {
            if (!pending.Remove(id, out Pending p)) continue;
            try { p.OnReply?.Invoke(false, "The host did not answer.", null); }
            catch (Exception e) { Log.Info("net: timeout handler failed: " + e.Message); }
        }
    }
}
