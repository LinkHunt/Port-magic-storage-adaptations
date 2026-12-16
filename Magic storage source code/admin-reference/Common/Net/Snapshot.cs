using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Storage;
using UnifiedStorage.Content.TileEntities;

namespace UnifiedStorage.Common.Net;

/// <summary>
/// A copy of one storage network (heart, stations and every unit with its items) that the host sends to a player who opens the storage screen.
/// The player's screen reads it exactly as it reads a live network; the host stays the only place where items really move.
/// </summary>
public static class Snapshot
{
    const byte Version = 1;

    public static void Write(BinaryWriter w, ResolvedNetwork n)
    {
        w.Write(Version);
        w.Write(n.Valid);
        w.Write(n.Error ?? "");
        w.Write(n.Truncated);
        w.Write(n.HasCrafting);
        w.Write(n.HasAccess);

        bool hasHeart = n.Valid && n.Heart != null;
        w.Write(hasHeart);
        if (!hasHeart) return;

        w.Write(n.HeartPos?.X ?? -1);
        w.Write(n.HeartPos?.Y ?? -1);

        StorageHeartEntity heart = n.Heart;
        w.Write7BitEncodedInt(heart.Stations.Count);
        foreach (int t in heart.Stations) w.Write(ItemIds.ToId(t));
        w.Write7BitEncodedInt(heart.LostStations.Count);
        w.Write7BitEncodedInt(heart.Graves.Count);
        foreach (int t in heart.Graves) w.Write(ItemIds.ToId(t));

        w.Write7BitEncodedInt(n.Units.Count);
        foreach (StorageUnitEntity u in n.Units)
        {
            w.Write((int)u.Position.X);
            w.Write((int)u.Position.Y);
            w.Write((byte)u.Tier);
            w.Write(u.Inactive);
            NetItems.Write(w, NetItems.Of(u.Store));
        }
    }

    /// <summary>
    /// Builds a network from a snapshot. Its heart and units are loose copies, not tile entities of the world,
    /// so nothing done to them changes the world: the player asks the host to do that.
    /// </summary>
    public static ResolvedNetwork Read(BinaryReader r)
    {
        byte version = r.ReadByte();
        if (version != Version) throw new InvalidDataException("storage snapshot version " + version);

        var n = new ResolvedNetwork { Valid = r.ReadBoolean() };
        string error = r.ReadString();
        n.Error = error.Length == 0 ? null : error;
        n.Truncated = r.ReadBoolean();
        n.HasCrafting = r.ReadBoolean();
        n.HasAccess = r.ReadBoolean();

        if (!r.ReadBoolean())
        {
            n.Valid = false;
            return n;
        }

        int hx = r.ReadInt32(), hy = r.ReadInt32();
        if (hx >= 0 && hy >= 0) n.HeartPos = (hx, hy);

        var heart = new StorageHeartEntity();
        int count = r.Read7BitEncodedInt();
        CheckCount(count);
        for (int i = 0; i < count; i++)
        {
            string id = r.ReadString();
            int type = ItemIds.FromId(id);
            if (type > 0) heart.Stations.Add(type);
            else heart.LostStations.Add(id);
        }
        int lost = r.Read7BitEncodedInt();
        CheckCount(lost);
        for (int i = 0; i < lost; i++) heart.LostStations.Add("?");
        count = r.Read7BitEncodedInt();
        CheckCount(count);
        for (int i = 0; i < count; i++)
        {
            int type = ItemIds.FromId(r.ReadString());
            if (type > 0) heart.Graves.Add(type);
        }
        n.Heart = heart;

        int units = r.Read7BitEncodedInt();
        CheckCount(units);
        for (int i = 0; i < units; i++)
        {
            r.ReadInt32();
            r.ReadInt32();
            int tier = r.ReadByte();
            bool inactive = r.ReadBoolean();
            var unit = new StorageUnitEntity { Tier = tier, Inactive = inactive };
            unit.Store = new ItemStore(StorageDefs.SlotsForTier(tier), ItemIds.MaxStackOf);
            NetItems.Fill(unit.Store, NetItems.Read(r));
            n.Units.Add(unit);
        }
        n.Group = new StorageGroup(n.Units.Select(u => u.Store));
        return n;
    }

    static void CheckCount(int n)
    {
        if (n < 0 || n > 100000) throw new InvalidDataException("bad count in storage snapshot");
    }

    /// <summary>A number that changes whenever anything a player could see in the network changes.</summary>
    public static ulong Signature(ResolvedNetwork n)
    {
        ulong h = 14695981039346656037UL;
        void Mix(long v)
        {
            unchecked
            {
                h ^= (ulong)v;
                h *= 1099511628211UL;
            }
        }

        Mix(n.Valid ? 1 : 0);
        Mix(n.Truncated ? 1 : 0);
        Mix(n.HasCrafting ? 1 : 0);
        Mix(n.HasAccess ? 1 : 0);
        Mix(n.Error == null ? 0 : n.Error.Length);
        if (n.HeartPos is { } hp) { Mix(hp.X); Mix(hp.Y); }
        if (n.Heart != null)
        {
            foreach (int t in n.Heart.Stations) Mix(t);
            Mix(-7);
            foreach (int t in n.Heart.Graves) Mix(t);
            Mix(n.Heart.LostStations.Count);
        }
        foreach (StorageUnitEntity u in n.Units)
        {
            Mix(u.Position.X);
            Mix(u.Position.Y);
            Mix(u.Tier);
            Mix(u.Inactive ? 1 : 0);
            Mix(RuntimeHelpers.GetHashCode(u.Store));
            Mix(u.Store.Rev);
            Mix(u.Store.Used);
        }
        return h;
    }
}
