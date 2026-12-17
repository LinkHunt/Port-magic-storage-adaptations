using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;
using magicstoragerework.Components;
using magicstoragerework.Items;
using magicstoragerework.Storage;

namespace magicstoragerework.Tiles;

public sealed class StorageHeartTile : ModTile
{
    public override string Texture => "Assets/original/Components/StorageHeart";
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileSolid[Type] = false;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.newTile.Origin = new Point16(1, 1);
        TileObjectData.newTile.CoordinateHeights = new int[] { 16, 18 };
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.newTile.HookCheckIfCanPlace = new PlacementHook(StoragePlacement.CanPlace, -1, 0, true);
        TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
        TileObjectData.newAlternate.AnchorBottom = AnchorData.Empty;
        TileObjectData.addAlternate(0);
        TileObjectData.newTile.HookPostPlaceMyPlayer =
            ModContent.GetInstance<StorageHeartEntity>().Generic_HookPostPlaceMyPlayer;
        TileObjectData.addTile(Type);
        RegisterItemDrop(ModContent.ItemType<StorageHeartItem>());
        AddMapEntry(new Color(190, 65, 80));
    }

    public override bool CanKillTile(int i, int j, ref bool blockDamaged)
    {
        Point16 topLeft = TileObjectData.TopLeft(i, j);
        if (TileEntity.TryGet(topLeft.X, topLeft.Y, out StorageHeartEntity heart)
            && heart.HasQuarantinedRecords)
            return false;

        return true;
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient
            && TileEntity.TryGet(i, j, out StorageHeartEntity heart))
        {
            var source = new EntitySource_TileBreak(i, j);
            // Match the admin reference: installed stations and gravestones are returned
            // when their owning Heart is destroyed, rather than silently deleted.
            foreach (Item item in heart.Stations.Concat(heart.Graves))
            {
                if (item.IsNull || item.IsAir || item.stack <= 0)
                    continue;

                Item.RequestNewItem(source, new Vector2(i * 16 + 16, j * 16 + 16), item, NewItemOwnership.None);
            }
        }

        ModContent.GetInstance<StorageHeartEntity>().Kill(i, j);
    }
}

public sealed class StorageUnitTile : ModTile
{
    public override string Texture => "Assets/original/Components/StorageUnit";
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileSolid[Type] = false;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.newTile.Origin = new Point16(1, 1);
        TileObjectData.newTile.CoordinateHeights = new int[] { 16, 18 };
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.newTile.HookCheckIfCanPlace = new PlacementHook(StoragePlacement.CanPlace, -1, 0, true);
        TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
        TileObjectData.newAlternate.AnchorBottom = AnchorData.Empty;
        TileObjectData.addAlternate(0);
        // Six horizontal frames encode empty/partial/full × active/inactive.
        // Tier rows are selected from StorageUnitEntity; the item has no tier style.
        TileObjectData.newTile.StyleHorizontal = true;
        TileObjectData.newTile.StyleMultiplier = 6;
        TileObjectData.newTile.StyleWrapLimit = 6;
        TileObjectData.newTile.HookPostPlaceMyPlayer =
            ModContent.GetInstance<StorageUnitEntity>().Generic_HookPostPlaceMyPlayer;
        TileObjectData.addTile(Type);
        // Every tier drops the same generic Storage Unit item, as in admin reference.
        RegisterItemDrop(ModContent.ItemType<StorageUnitItem>());
        AddMapEntry(new Color(115, 125, 165));
    }

    /// <summary>
    /// Admin-reference interaction: hold a matching Upgrade Item and tap the unit.
    /// Upgrade eligibility depends on the unit tier, not whether a Heart is connected.
    /// </summary>
    public override bool RightClick(int i, int j)
    {
        Point16 topLeft = TileObjectData.TopLeft(i, j);
        if (!TileEntity.TryGet(topLeft.X, topLeft.Y, out StorageUnitEntity unit))
            return true;

        Item held = Main.LocalPlayer.HeldItem;
        if (StorageUnitTools.TryUse(held, unit, i, j))
            return true;

        if (!StorageUpgradeRegistry.TryGet(held.type, out StorageUpgradeDefinition upgrade))
        {
            string state = unit.Inactive ? " It is switched off." : " Hold a matching upgrade and tap to apply it.";
            Main.NewText($"Storage Unit ({StorageTier.GetName(unit.Tier)}): {unit.UsedSlots}/{unit.EffectiveCapacity} slots used.{state}");
            return true;
        }

        if (unit.Tier != upgrade.RequiredTier)
        {
            Main.NewText($"That upgrade needs a {StorageTier.GetName(upgrade.RequiredTier)} Storage Unit; this one is {StorageTier.GetName(unit.Tier)}.");
            return true;
        }

        // Mutate the existing TileEntity. Its ItemIO inventory remains untouched.
        if (!unit.TryUpgradeTo(upgrade.TargetTier))
        {
            Main.NewText("Storage Unit upgrade failed. No item was consumed.");
            return true;
        }

        held.stack -= 1;
        if (held.stack <= 0)
        {
            held.SetDefaults(0, default);
            held.stack = 0;
        }

        SoundEngine.PlaySound(SoundID.Item37);
        Main.NewText($"Storage Unit upgraded to {StorageTier.GetName(unit.Tier)}: {unit.EffectiveCapacity} slots. Items kept.");
        return true;
    }

    public override bool CanKillTile(int i, int j, ref bool blockDamaged)
    {
        if (!WorldGen.InWorld(i, j))
            return true;

        // TileEntity positions are stored at the 2x2 object's top-left.
        // CanKillTile receives the exact clicked cell, which may be any corner.
        Tile clicked = Main.tile[i, j];
        int entityX = i - (clicked.TileFrameX % 36 == 18 ? 1 : 0);
        int entityY = j - (clicked.TileFrameY % 36 == 18 ? 1 : 0);

        if (TileEntity.TryGet(entityX, entityY, out StorageUnitEntity unit) && !unit.IsEmpty)
            return false;

        return true;
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
        => ModContent.GetInstance<StorageUnitEntity>().Kill(i, j);
}

public sealed class StorageConnectorTile : ModTile
{
    public override string Texture => "Assets/original/Components/StorageConnector";
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileSolid[Type] = false;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
        TileObjectData.newTile.HookCheckIfCanPlace = new PlacementHook(StoragePlacement.CanPlace, -1, 0, true);
        TileObjectData.addTile(Type);
        RegisterItemDrop(ModContent.ItemType<StorageConnectorItem>());
        AddMapEntry(new Color(145, 145, 155));
    }
}
