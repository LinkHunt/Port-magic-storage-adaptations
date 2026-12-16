using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;
using UnifiedStorage.Common.Storage;
using UnifiedStorage.Content.TileEntities;
using UnifiedStorage.Content.Tiles;

namespace UnifiedStorage.Common.Game;

public class ResolvedNetwork
{
    public bool Valid;
    public string Error;
    public bool Truncated;
    public Dictionary<(int X, int Y), NetKind> Cells = new();
    public StorageHeartEntity Heart;
    public (int X, int Y)? HeartPos;
    public List<StorageUnitEntity> Units = new();
    public StorageGroup Group = new();
    public bool HasCrafting;
    public bool HasAccess;
}

public class ConnectedUnits
{
    public List<StorageUnitEntity> Units = new();
    public int Used;
    public int Capacity;
    public bool HasHeart;
}

/// <summary>Finds the network a tile belongs to and resolves it into units, heart and stations.</summary>
public static class NetworkAccess
{
    static Dictionary<int, NetKind> kinds;

    static Dictionary<int, NetKind> Kinds()
    {
        if (kinds == null)
        {
            kinds = new Dictionary<int, NetKind>
            {
                [ModContent.TileType<StorageHeartTile>()] = NetKind.Heart,
                [ModContent.TileType<StorageUnitTile>()] = NetKind.Unit,
                [ModContent.TileType<StorageConnectorTile>()] = NetKind.Connector,
                [ModContent.TileType<StorageAccessTile>()] = NetKind.Access,
                [ModContent.TileType<StorageCraftingTile>()] = NetKind.Crafting,
            };
        }
        return kinds;
    }

    /// <summary>Call when mods reload so cached tile types are rebuilt.</summary>
    public static void Reset() => kinds = null;

    static NetKind? KindAt(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY) return null;
        Tile tile = Main.tile[x, y];
        if (!tile.HasTile) return null;
        return Kinds().TryGetValue(tile.TileType, out var k) ? k : null;
    }

    static (int X, int Y)? OwnerAt(int x, int y)
    {
        var p = TileObjectData.TopLeft(x, y);
        return (p.X, p.Y);
    }

    public static bool IsStorageTile(int x, int y) => KindAt(x, y) != null;

    public static ResolvedNetwork Resolve(int x, int y)
    {
        var scan = NetworkScan.Scan(x, y, KindAt, StorageDefs.MaxNetworkCells);
        var sum = NetworkScan.Summarize(scan.Cells, OwnerAt);
        var res = new ResolvedNetwork
        {
            Valid = sum.Valid,
            Error = sum.Error,
            Truncated = scan.Truncated,
            Cells = scan.Cells,
            HeartPos = sum.Heart == null ? null : (sum.Heart.X, sum.Heart.Y),
            HasCrafting = sum.Of(NetKind.Crafting).Count > 0,
            HasAccess = sum.Of(NetKind.Access).Count > 0,
        };
        if (!sum.Valid) return res;

        if (!TileEntity.TryGet(sum.Heart.X, sum.Heart.Y, out StorageHeartEntity heart))
        {
            res.Valid = false;
            res.Error = "NoHeartData";
            return res;
        }
        res.Heart = heart;
        foreach (var u in sum.Of(NetKind.Unit))
            if (TileEntity.TryGet(u.X, u.Y, out StorageUnitEntity e) && !e.Inactive) res.Units.Add(e);
        res.Group = new StorageGroup(res.Units.Select(u => u.Store));
        return res;
    }

    public static ConnectedUnits Connected(int x, int y)
    {
        var scan = NetworkScan.Scan(x, y, KindAt, StorageDefs.MaxNetworkCells);
        var sum = NetworkScan.Summarize(scan.Cells, OwnerAt);
        var result = new ConnectedUnits { HasHeart = sum.HeartCount > 0 };
        foreach (var u in sum.Of(NetKind.Unit))
            if (TileEntity.TryGet(u.X, u.Y, out StorageUnitEntity e) && !e.Inactive) result.Units.Add(e);
        result.Used = result.Units.Sum(u => u.UsedSlots);
        result.Capacity = result.Units.Sum(u => u.Capacity);
        return result;
    }
}
