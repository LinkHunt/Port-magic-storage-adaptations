using System.Linq;

namespace UnifiedStorage.Common.Storage;

public readonly record struct StorageTier(int Id, string Name, int Slots);
public readonly record struct StorageUpgradeDef(string Item, int Requires, int Gives);

public enum NetKind { Heart, Unit, Connector, Access, Crafting }

/// <summary>Constants and tier tables.</summary>
public static class StorageDefs
{
    public const int BaseSlots = 40;
    public const int MaxNetworkCells = 6000;
    public const int MaxStations = 24;
    public const int DepositFirstSlot = 10;
    public const int DepositLastSlot = 49;
    public const int GraveyardRequired = 7;

    public static readonly StorageTier[] Tiers =
    [
        new(0, "Basic", 40),
        new(1, "Demonite/Crimtane", 80),
        new(2, "Hellstone", 120),
        new(3, "Hallowed", 160),
        new(4, "Blue Chlorophyte", 240),
        new(5, "Luminite", 320),
        new(6, "Terra", 640),
    ];

    public static readonly StorageUpgradeDef[] Upgrades =
    [
        new("DemoniteStorageUpgrade", 0, 1),
        new("CrimtaneStorageUpgrade", 0, 1),
        new("HellstoneStorageUpgrade", 1, 2),
        new("HallowedStorageUpgrade", 2, 3),
        new("BlueChlorophyteStorageUpgrade", 3, 4),
        new("LuminiteStorageUpgrade", 4, 5),
        new("TerraStorageUpgrade", 5, 6),
    ];

    public static readonly string[] GraveyardItems =
    [
        "Tombstone", "GraveMarker", "CrossGraveMarker", "Headstone", "Gravestone", "Obelisk",
        "RichGravestone1", "RichGravestone2", "RichGravestone3", "RichGravestone4", "RichGravestone5",
    ];

    public static readonly string[] CombinedStationTiles =
    [
        "WorkBenches", "Furnaces", "Anvils", "Sawmill", "Loom", "CookingPots", "Kegs", "Bookcases",
        "TinkerersWorkbench", "Bottles", "AlchemyTable", "CrystalBall",
    ];

    static int Clamp(int tier) => System.Math.Max(0, System.Math.Min(Tiers.Length - 1, tier));
    public static int SlotsForTier(int tier) => Tiers[Clamp(tier)].Slots;
    public static string TierName(int tier) => Tiers[Clamp(tier)].Name;
    public static StorageUpgradeDef? UpgradeFor(string itemName)
        => Upgrades.Where(u => u.Item == itemName).Select(u => (StorageUpgradeDef?)u).FirstOrDefault();
}
