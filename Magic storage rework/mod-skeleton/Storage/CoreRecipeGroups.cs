using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace magicstoragerework.Storage;

/// <summary>
/// The recipe groups used by the original core component recipes.
/// Only vanilla ingredients are included because MSR does not port unrelated
/// Magic Storage content such as Shadow Diamond.
/// </summary>
public sealed class CoreRecipeGroups : ModSystem
{
    public override void AddRecipeGroups()
    {
        RecipeGroup.Register(
            "MagicStorage:AnyDiamond",
            () => $"Any {Lang.GetItemNameValue(ItemID.Diamond)}",
            ItemID.Diamond);

        int[] chests = Enumerable.Range(1, ItemID.Count - 1)
            .Select(id => ContentSamples.ItemsByType[id])
            .Where(item => !item.IsNull && !item.IsAir
                && item.createTile >= 0
                && TileID.Sets.BasicChest[item.createTile])
            .Select(item => item.type)
            .Prepend(ItemID.Chest)
            .Distinct()
            .ToArray();

        RecipeGroup.Register(
            "MagicStorage:AnyChest",
            () => $"Any {Lang.GetItemNameValue(ItemID.Chest)}",
            chests);

        RecipeGroup.Register(
            "MagicStorage:AnySilverBar",
            () => $"Any {Lang.GetItemNameValue(ItemID.SilverBar)}",
            ItemID.SilverBar,
            ItemID.TungstenBar);
    }
}
