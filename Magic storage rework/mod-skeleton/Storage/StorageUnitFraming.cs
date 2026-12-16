using Terraria;
using Terraria.DataStructures;
using magicstoragerework.Tiles;

namespace magicstoragerework.Storage;

/// <summary>
/// Mirrors the original Storage Unit sprite sheet:
/// X = fullness column (0/1/2), plus 3 columns when inactive;
/// Y = original variant row (0 Basic through 7 Terra; Demonite/Crimtane are separate rows).
/// Each frame is a 2x2 object with 18-pixel frame spacing.
/// </summary>
public static class StorageUnitFraming
{
    public static void GetFrame(int style, int usedSlots, int capacity, bool inactive,
        out short frameX, out short frameY)
    {
        int fullness = usedSlots <= 0 ? 0 : usedSlots >= capacity ? 2 : 1;
        int column = fullness + (inactive ? 3 : 0);
        frameX = (short)(column * 36);
        int row = style < StorageTier.StyleBasic ? StorageTier.StyleBasic : style > StorageTier.StyleTerra ? StorageTier.StyleTerra : style;
        frameY = (short)(row * 36);
    }

    public static bool Apply(StorageUnitEntity entity)
    {
        if (entity == null || !WorldGen.InWorld(entity.Position.X + 1, entity.Position.Y + 1))
            return false;

        GetFrame(entity.Style, entity.UsedSlots, entity.Capacity, entity.Inactive,
            out short frameX, out short frameY);

        Set(entity.Position.X, entity.Position.Y, frameX, frameY);
        Set(entity.Position.X + 1, entity.Position.Y, (short)(frameX + 18), frameY);
        Set(entity.Position.X, entity.Position.Y + 1, frameX, (short)(frameY + 18));
        Set(entity.Position.X + 1, entity.Position.Y + 1, (short)(frameX + 18), (short)(frameY + 18));
        return true;
    }

    private static void Set(int x, int y, short frameX, short frameY)
    {
        Tile tile = Main.tile[x, y];
        if (!tile.HasTile || tile.TileType != Terraria.ModLoader.ModContent.TileType<StorageUnitTile>())
            return;

        tile.TileFrameX = frameX;
        tile.TileFrameY = frameY;
    }
}
