namespace magicstoragerework.Storage;

/// <summary>
/// Capacity tiers and the original sprite-sheet rows are different concepts:
/// Demonite and Crimtane share capacity tier 1 but occupy rows 1 and 2.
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

    public const int StyleBasic = 0;
    public const int StyleDemonite = 1;
    public const int StyleCrimtane = 2;
    public const int StyleHellstone = 3;
    public const int StyleHallowed = 4;
    public const int StyleBlueChlorophyte = 5;
    public const int StyleLuminite = 6;
    public const int StyleTerra = 7;

    private static readonly int[] Capacities = { 40, 80, 120, 160, 240, 320, 640 };

    public static int Clamp(int tier)
        => tier < 0 ? 0 : tier >= Capacities.Length ? Capacities.Length - 1 : tier;

    public static int GetCapacity(int tier) => Capacities[Clamp(tier)];

    public static bool CanUpgradeTo(int currentTier, int targetTier)
    {
        if (targetTier < 0 || targetTier >= Capacities.Length)
            return false;

        return targetTier == Clamp(currentTier) + 1;
    }

    public static bool TryGetTierFromStyle(int style, out int tier)
    {
        tier = style switch
        {
            StyleBasic => Basic,
            StyleDemonite or StyleCrimtane => DemoniteCrimtane,
            StyleHellstone => Hellstone,
            StyleHallowed => Hallowed,
            StyleBlueChlorophyte => BlueChlorophyte,
            StyleLuminite => Luminite,
            StyleTerra => Terra,
            _ => -1
        };
        return tier >= 0;
    }

    public static bool IsStyleForTier(int tier, int style)
        => TryGetTierFromStyle(style, out int styleTier) && styleTier == tier;
}
