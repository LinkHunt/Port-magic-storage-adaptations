using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace magicstoragerework.Items;

/// <summary>Shared placeable-item defaults for the core MSR blocks.</summary>
public abstract class CorePlaceableItem : ModItem
{
    protected abstract int PlacedTile { get; }

    protected virtual int StackLimit => 99;
    protected virtual int ItemWidth => 26;
    protected virtual int ItemHeight => 26;
    protected virtual int Rarity => ItemRarityID.White;
    protected virtual int Value => 0;
    protected virtual byte UseStyle => (byte)ItemUseStyleID.Swing;
    protected virtual int UseTime => 10;
    protected virtual int UseAnimation => 15;
    protected virtual int PlaceStyle => 0;

    public override void SetDefaults()
    {
        Item.width = ItemWidth;
        Item.height = ItemHeight;
        Item.maxStack = StackLimit;
        Item.useTurn = true;
        Item.autoReuse = true;
        Item.useAnimation = UseAnimation;
        Item.useTime = UseTime;
        Item.useStyle = UseStyle;
        Item.consumable = true;
        Item.rare = Rarity;
        Item.value = Value;
        Item.createTile = PlacedTile;
        Item.placeStyle = PlaceStyle;
    }
}
