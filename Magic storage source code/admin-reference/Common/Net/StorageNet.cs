using System;
using System.Collections.Generic;
using System.IO;
using Terraria;

namespace UnifiedStorage.Common.Net;

/// <summary>
/// Entry point of the mod's packets. The game hands a packet over on its network thread and the memory is only valid during the call,
/// so the bytes are copied and handled on the next game tick, on the game's own thread.
/// </summary>
public static class StorageNet
{
    static readonly object gate = new();
    static readonly Queue<(int From, byte[] Data)> queue = new();

    public static void Receive(BinaryReader reader, int from)
    {
        long left = reader.BaseStream.Length - reader.BaseStream.Position;
        if (left <= 0 || left > 70000) return;
        byte[] data = reader.ReadBytes((int)left);
        lock (gate)
        {
            if (queue.Count < 4000) queue.Enqueue((from, data));
        }
    }

    public static void Reset()
    {
        lock (gate) queue.Clear();
        StorageNetServer.Reset();
        StorageNetClient.Reset();
    }

    /// <summary>Handles what arrived since the last tick, and sends the server's snapshots. Called once per game tick.</summary>
    public static void Update()
    {
        while (true)
        {
            (int From, byte[] Data) item;
            lock (gate)
            {
                if (queue.Count == 0) break;
                item = queue.Dequeue();
            }
            try
            {
                using var ms = new MemoryStream(item.Data, false);
                using var r = new BinaryReader(ms);
                var type = (Msg)r.ReadByte();
                if (NetRole.RemoteClient) StorageNetClient.Handle(type, r);
                else if (NetRole.Serves) StorageNetServer.Handle(type, r, item.From);
            }
            catch (Exception e) { Log.Info("net: a packet failed: " + e.Message); }
        }

        if (NetRole.Serves) StorageNetServer.Tick();
        if (NetRole.RemoteClient) StorageNetClient.Tick();
    }
}
