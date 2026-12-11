using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using System.Collections.Generic;

namespace ExampleMod.Systems
{
    public class ExampleSystem : ModSystem
    {
        public event System.Action Changed;
        public delegate void Hnd(int x);

        public override void Load()
        {
            On.Terraria.Player.Update += Player_Update;
            Main.OnTickForThirdPartySoftwareOnly += () => { };
            Changed += OnChanged;
        }

        public override void Unload() { On.Terraria.Player.Update -= Player_Update; }

        public override void SaveWorldData(Terraria.ModLoader.IO.TagCompound tag) { tag["x"] = 1; }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) { layers.Clear(); }

        public override void NetSend(System.IO.BinaryWriter w) { w.Write(1); }

        private static void Player_Update(Action orig, Player self) { orig(self); }
        private void OnChanged() { }
        public void UpdateStuff() { Main.NewText("x"); Mod.Logger.Info("a", 1, 2); }
    }

    public static class Ext
    {
        public static int Double(this int v) => v * 2;
    }
}
