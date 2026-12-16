using Terraria.ModLoader;
using magicstoragerework.Items;

namespace magicstoragerework.Storage;

public readonly struct StorageUpgradeDefinition
{
    public int RequiredTier { get; }
    public int TargetTier { get; }

    public StorageUpgradeDefinition(int requiredTier, int targetTier)
    {
        RequiredTier = requiredTier;
        TargetTier = targetTier;
    }
}

/// <summary>
/// Central equivalent of admin StorageDefs.Upgrades.
/// Demonite and Crimtane are alternate materials for the same first upgrade.
/// </summary>
public static class StorageUpgradeRegistry
{
    public static bool TryGet(int itemType, out StorageUpgradeDefinition definition)
    {
        if (itemType == ModContent.ItemType<DemoniteStorageUpgradeItem>()
            || itemType == ModContent.ItemType<CrimtaneStorageUpgradeItem>())
        {
            definition = new(StorageTier.Basic, StorageTier.DemoniteCrimtane);
            return true;
        }

        if (itemType == ModContent.ItemType<HellstoneStorageUpgradeItem>())
        {
            definition = new(StorageTier.DemoniteCrimtane, StorageTier.Hellstone);
            return true;
        }

        if (itemType == ModContent.ItemType<HallowedStorageUpgradeItem>())
        {
            definition = new(StorageTier.Hellstone, StorageTier.Hallowed);
            return true;
        }

        if (itemType == ModContent.ItemType<BlueChlorophyteStorageUpgradeItem>())
        {
            definition = new(StorageTier.Hallowed, StorageTier.BlueChlorophyte);
            return true;
        }

        if (itemType == ModContent.ItemType<LuminiteStorageUpgradeItem>())
        {
            definition = new(StorageTier.BlueChlorophyte, StorageTier.Luminite);
            return true;
        }

        if (itemType == ModContent.ItemType<TerraStorageUpgradeItem>())
        {
            definition = new(StorageTier.Luminite, StorageTier.Terra);
            return true;
        }

        definition = default;
        return false;
    }
}
