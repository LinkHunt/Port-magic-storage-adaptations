using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Net;
using UnifiedStorage.Common.Storage;
using UnifiedStorage.Content.Tiles;

namespace UnifiedStorage.Content.TileEntities;

public class StorageUnitEntity : ModTileEntity
{
    public int Tier;
    /// <summary>A switched-off unit keeps its items but is left out of the network.</summary>
    public bool Inactive;
    public ItemStore Store = new(StorageDefs.BaseSlots, ItemIds.MaxStackOf);

    /// <summary>
    /// How many slots are used, as the host told this player. Players who joined a world do not get a unit's items
    /// (the storage screen gets them when it opens), only how full it is, so the block can still show its light.
    /// </summary>
    public int NetUsed;

    public int Capacity => StorageDefs.SlotsForTier(Tier);

    /// <summary>Slots in use: the real count where the items are here, otherwise the count the host sent.</summary>
    public int UsedSlots => Math.Max(Store.Used, NetUsed);

    int lastVisual = -1;

    /// <summary>Tier, switched-off state and how full the unit is: everything the block's picture depends on.</summary>
    int Visual
    {
        get
        {
            int used = UsedSlots;
            int fullness = used <= 0 ? 0 : used >= Capacity ? 2 : 1;
            return Tier | (Inactive ? 16 : 0) | (fullness << 5);
        }
    }

    /// <summary>
    /// On the machine that owns the world, tells the other players when the picture of this unit changes.
    /// The items themselves are not sent: only players with the storage screen open get them, as a snapshot.
    /// </summary>
    public override void Update()
    {
        if (!NetRole.Serves) return;
        if ((Main.GameUpdateCount + (uint)ID) % 6u != 0) return;
        int v = Visual;
        if (lastVisual < 0) { lastVisual = v; return; }
        if (v == lastVisual) return;
        lastVisual = v;
        NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, default, ID);
    }

    public override bool IsTileValidForEntity(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        return tile.HasTile && tile.TileType == ModContent.TileType<StorageUnitTile>();
    }

    public void SetTier(int tier)
    {
        Tier = tier;
        Store.SetCapacity(StorageDefs.SlotsForTier(tier));
    }

    public override void SaveData(TagCompound tag)
    {
        tag["tier"] = Tier;
        tag["inactive"] = Inactive;
        tag["items"] = Store.ToSave(ItemIds.ToId);
    }

    public override void LoadData(TagCompound tag)
    {
        Tier = Math.Max(0, tag.GetInt("tier"));
        Inactive = tag.ContainsKey("inactive") && tag.GetBool("inactive");
        Store = new ItemStore(StorageDefs.SlotsForTier(Tier), ItemIds.MaxStackOf);
        Store.LoadSave(tag.GetList<TagCompound>("items"), ItemIds.FromId);
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(Tier);
        writer.Write(Inactive);
        writer.Write(UsedSlots);
    }

    public override void NetReceive(BinaryReader reader)
    {
        Tier = reader.ReadInt32();
        Inactive = reader.ReadBoolean();
        NetUsed = reader.ReadInt32();
        Store = new ItemStore(StorageDefs.SlotsForTier(Tier), ItemIds.MaxStackOf);
    }
}

public class StorageHeartEntity : ModTileEntity
{
    /// <summary>Item types of installed crafting stations.</summary>
    public List<int> Stations = new();
    /// <summary>Save ids of stations whose mod is currently not loaded (kept so they are not lost).</summary>
    public List<string> LostStations = new();
    /// <summary>Gravestone item types installed to satisfy the graveyard biome.</summary>
    public List<int> Graves = new();

    public int StationSlotsFree => Math.Max(0, StorageDefs.MaxStations - Stations.Count - LostStations.Count);

    public override bool IsTileValidForEntity(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        return tile.HasTile && tile.TileType == ModContent.TileType<StorageHeartTile>();
    }

    public override void SaveData(TagCompound tag)
    {
        var ids = Stations.Select(ItemIds.ToId).ToList();
        ids.AddRange(LostStations);
        tag["stations"] = ids;
        tag["graves"] = Graves.Select(ItemIds.ToId).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        Stations = new();
        LostStations = new();
        foreach (string id in tag.GetList<string>("stations"))
        {
            int type = ItemIds.FromId(id);
            if (type > 0) Stations.Add(type);
            else if (!string.IsNullOrEmpty(id)) LostStations.Add(id);
        }
        Graves = new();
        foreach (string id in tag.GetList<string>("graves"))
        {
            int type = ItemIds.FromId(id);
            if (type > 0) Graves.Add(type);
        }
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(Stations.Count);
        foreach (int t in Stations) writer.Write(ItemIds.ToId(t));
        writer.Write(Graves.Count);
        foreach (int t in Graves) writer.Write(ItemIds.ToId(t));
    }

    public override void NetReceive(BinaryReader reader)
    {
        Stations = new();
        Graves = new();
        int n = reader.ReadInt32();
        for (int k = 0; k < n; k++) { int t = ItemIds.FromId(reader.ReadString()); if (t > 0) Stations.Add(t); }
        n = reader.ReadInt32();
        for (int k = 0; k < n; k++) { int t = ItemIds.FromId(reader.ReadString()); if (t > 0) Graves.Add(t); }
    }
}

/// <summary>A Remote Access block: remembers the Storage Heart it was linked to with a Locator.</summary>
public class RemoteAccessEntity : ModTileEntity
{
    public int HeartX = -1;
    public int HeartY = -1;

    public bool Linked => HeartX >= 0 && HeartY >= 0;

    public override bool IsTileValidForEntity(int x, int y)
    {
        Tile tile = Main.tile[x, y];
        return tile.HasTile && tile.TileType == ModContent.TileType<RemoteAccessTile>();
    }

    public override void SaveData(TagCompound tag)
    {
        tag["heartX"] = HeartX;
        tag["heartY"] = HeartY;
    }

    public override void LoadData(TagCompound tag)
    {
        HeartX = tag.ContainsKey("heartX") ? tag.GetInt("heartX") : -1;
        HeartY = tag.ContainsKey("heartY") ? tag.GetInt("heartY") : -1;
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(HeartX);
        writer.Write(HeartY);
    }

    public override void NetReceive(BinaryReader reader)
    {
        HeartX = reader.ReadInt32();
        HeartY = reader.ReadInt32();
    }
}
