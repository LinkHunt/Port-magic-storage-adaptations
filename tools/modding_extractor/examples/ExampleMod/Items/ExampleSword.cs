using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Newtonsoft.Json;

namespace ExampleMod.Items
{
    public class ExampleSword : ModItem
    {
        public override void SetStaticDefaults()
        {
            // Item.damage = 999; (komentar tidak boleh terhitung)
            Item.ResearchUnlockCount = 1;
        }

        public override void SetDefaults()
        {
            Item.damage = 50;
            Item.DamageType = DamageClass.Melee;
            Item.rare = ItemRarityID.Blue;
            string s = "Main.NotAnApi.Call()";
        }

        public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips)
        {
            tooltips.Add(new TooltipLine(Mod, "Tip", "hi"));
        }

        public override void AddRecipes()
        {
            CreateRecipe().AddIngredient(ItemID.IronBar, 5).AddTile(TileID.Anvils).Register();
        }

        public void OnHitHelper(Player player) { player.statLife += 5; }
    }

    [Autoload(false)]
    public abstract class BaseThing : ModItem { }
}
