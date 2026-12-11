namespace Terraria.ModLoader {
  public abstract class ModType { }
  public abstract class ModItem : ModType {
     public Item Item { get; }
     public Mod Mod { get; }
     public virtual void SetDefaults() {}
     public virtual void SetStaticDefaults() {}
     public virtual void AddRecipes() {}
     public virtual void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips) {}
     public Recipe CreateRecipe(int amount = 1) { return null; }
  }
  public abstract class ModSystem : ModType { public virtual void Load() {} public virtual void Unload() {} }
  public class Mod { public ILog Logger; }
}
namespace Terraria { public class Item { public int damage; } public static class Main { public static void NewText(string s) {} } }
