using Terraria;
using Terraria.DataStructures;
using magicstoragerework.Tiles;

namespace magicstoragerework.Storage;

/// <summary>
/// Mirrors the original Storage Unit sprite sheet:
/// X = fullness column (0/1/2), plus 3 columns when inactive;
/// Y = entity-owned capacity tier row (0 Basic through 6 Terra).
/// Each frame is a 2x2 object with 18-pixel frame spacing.
/// </summary>
public static class StorageUnitFraming
{
    public static void GetFrame(int tier, int usedSlots, int capacity, bool inactive,
        out short frameX, out short frameY)
    {
        int fullness = usedSlots <= 0 ? 0 : usedSlots >= capacity ? 2 : 1;
        int column = fullness + (inactive ? 3 : 0);
        frameX = (short)(column * 36);
        int row = StorageTier.Clamp(tier);
        frameY = (short)(row * 36);
    }

    public static bool Apply(StorageUnitEntity entity)
    {
        if (entity == null)
            return false;

        int x = entity.Position.X;
        int y = entity.Position.Y;
        if (!WorldGen.InWorld(x, y) || !WorldGen.InWorld(x + 1, y + 1))
            return false;

        int tileType = Terraria.ModLoader.ModContent.TileType<StorageUnitTile>();
        Tile topLeft = Main.tile[x, y];
        Tile topRight = Main.tile[x + 1, y];
        Tile bottomLeft = Main.tile[x, y + 1];
        Tile bottomRight = Main.tile[x + 1, y + 1];

        // Validate the complete object before changing any frame.
        if (!IsUnitCell(topLeft, tileType) || !IsUnitCell(topRight, tileType)
            || !IsUnitCell(bottomLeft, tileType) || !IsUnitCell(bottomRight, tileType))
            return false;

        GetFrame(entity.Tier, entity.UsedSlots, entity.Capacity, entity.Inactive,
            out short frameX, out short frameY);

        topLeft.TileFrameX = frameX;
        topLeft.TileFrameY = frameY;
        topRight.TileFrameX = (short)(frameX + 18);
        topRight.TileFrameY = frameY;
        bottomLeft.TileFrameX = frameX;
        bottomLeft.TileFrameY = (short)(frameY + 18);
        bottomRight.TileFrameX = (short)(frameX + 18);
        bottomRight.TileFrameY = (short)(frameY + 18);
        return true;
    }

    private static bool IsUnitCell(Tile tile, int tileType)
        => tile != null && tile.HasTile && tile.TileType == tileType;

}
