namespace magicstoragerework.Storage;

/// <summary>
/// Built-in storage capacities from the original Magic Storage tier table.
/// Demonite and Crimtane are alternate tier-1 variants.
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

    /// <summary>
    /// Basic can branch into Demonite or Crimtane (both tier 1).
    /// All later upgrades must advance exactly one tier.
    /// </summary>
    public static bool CanUpgradeTo(int currentTier, int targetTier)
    {
        if (targetTier < 0 || targetTier >= Capacities.Length)
            return false;

        int current = Clamp(currentTier);
        return targetTier == current + 1;
    }
}
