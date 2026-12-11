"""Konstanta heuristik. Ini DUGAAN berbasis konvensi modding Terraria, BUKAN definisi API BunnyLoader."""
from __future__ import annotations

import re

BASE_CATEGORY = {
    "ModItem": "Item", "GlobalItem": "Item",
    "ModNPC": "NPC", "GlobalNPC": "NPC",
    "ModProjectile": "Projectile", "GlobalProjectile": "Projectile",
    "ModTile": "Tile", "GlobalTile": "Tile", "ModWall": "Tile", "GlobalWall": "Tile",
    "ModTileEntity": "TileEntity",
    "ModSystem": "System", "ModWorld": "System",
    "ModPlayer": "Player",
    "Mod": "Mod lifecycle",
    "UIState": "UI", "UIElement": "UI", "ModUIState": "UI", "UIPanel": "UI", "UIList": "UI",
}
# Tipe konten lain (kategori hook = Unknown, tapi tetap dianggap "content class")
CONTENT_BASES = set(BASE_CATEGORY) | {
    "ModType", "ModTexturedType", "ModBlockType", "ModBuff", "GlobalBuff", "ModPrefix",
    "ModDust", "ModMount", "ModBiome", "ModSceneEffect", "ModCommand", "ModConfig",
    "ModDamageClass", "ModRarity", "ModAccessorySlot", "ModWaterStyle", "ModBackgroundStyle",
}

NAME_CATEGORY_HINTS = [
    ("Network", re.compile(r"^(Net(Send|Receive)|HandlePacket|Receive\w*Packet|Send\w*Packet)|Sync")),
    ("UI", re.compile(r"Interface|UpdateUI|DrawUI")),
    ("World", re.compile(r"World|WorldGen|Wld")),
]

LIFECYCLE_REQUESTED = [
    "Load", "Unload", "PostSetupContent", "SetupContent", "Initialize", "Update", "SaveData",
    "LoadData", "SaveWorldData", "LoadWorldData", "ModifyInterfaceLayers", "UpdateUI",
    "NetSend", "NetReceive",
]
LIFECYCLE_EXTRA = [
    "SetStaticDefaults", "SetDefaults", "AddRecipes", "PostAddRecipes", "OnWorldLoad",
    "OnWorldUnload", "ClearWorld", "OnModLoad", "OnModUnload",
]

HOOK_NAME_RE = re.compile(r"^(On|Hook|Modify|Post|Pre|Update|Load|Unload|Save|Receive)(?:[A-Z_0-9]\w*)?$")

KEYWORDS = set("""abstract as base bool break byte case catch char checked class const continue decimal default
delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int
interface internal is lock long namespace new null object operator out override params private protected public
readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof
uint ulong unchecked unsafe ushort using virtual void volatile while var await async yield nameof when where
get set init value record with and or not""".split())

PLATFORM_NS_PREFIXES = ("System", "Microsoft", "Terraria", "ReLogic", "Mono", "MonoMod", "FNA", "Xna",
                        "BunnyLoader", "Bunny")
PLATFORM_ASM_PREFIXES = ("System", "mscorlib", "netstandard", "Microsoft", "Terraria", "ReLogic",
                         "Mono", "FNA", "Xna", "BunnyLoader", "Bunny", "tModLoader")

LINQ_NAMES = {"Select", "Where", "ToList", "ToArray", "Any", "All", "First", "FirstOrDefault", "Last",
              "OrderBy", "OrderByDescending", "Distinct", "Skip", "Take", "Sum", "Max", "Min", "Contains",
              "Cast", "OfType", "Concat", "GroupBy", "ToDictionary"}
