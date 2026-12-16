namespace magicstoragerework.Storage;

/// <summary>
/// Capacity tiers. Demonite and Crimtane Upgrade Items both advance a Basic unit to tier 1.
/// </summary>
public static class StorageTier
{
    public const int Basic = 0;
    public const int DemoniteCrimtane = 1;
    public const int Hellstone = 2;
    public const int Hallowed = 3;
    public const int BlueChlorophyte = 4;
    public const int Luminite = 5;
    public const int Terra = 6;

    private static readonly int[] Capacities = { 40, 80, 120, 160, 240, 320, 640 };

    public static int Clamp(int tier)
        => tier < 0 ? 0 : tier >= Capacities.Length ? Capacities.Length - 1 : tier;

    public static int GetCapacity(int tier) => Capacities[Clamp(tier)];

    private static readonly string[] Names =
    {
        "Basic", "Demonite/Crimtane", "Hellstone", "Hallowed",
        "Blue Chlorophyte", "Luminite", "Terra"
    };

    public static string GetName(int tier) => Names[Clamp(tier)];

    public static bool CanUpgradeTo(int currentTier, int targetTier)
    {
        if (targetTier < 0 || targetTier >= Capacities.Length)
            return false;

        return targetTier == Clamp(currentTier) + 1;
    }

}
