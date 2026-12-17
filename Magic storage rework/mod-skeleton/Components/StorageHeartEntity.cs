using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using magicstoragerework.Storage;
using magicstoragerework.Items;
using magicstoragerework.Tiles;

namespace magicstoragerework.Components;

/// <summary>
/// Storage Heart coordinator. The network resolver discovers adjacent units;
/// inventory remains owned by each StorageUnitEntity.
/// </summary>
public sealed class StorageHeartEntity : ModTileEntity
{
    private const int MainInventorySlotCount = 50;
    private const int DepositFirstSlot = 10;
    private const int DepositLastSlot = 49;
    public const int MaxInstalledStations = 24;
    public const int RequiredGravestones = 7;

    // Installed crafting stations and gravestones belong to the Heart, not the network inventory.
    // Keep complete ItemIO records so modded item data is retained where BunnyLoader supports it.
    public List<Item> Stations { get; } = new();
    public List<Item> Graves { get; } = new();

    /// <summary>True while unresolved station or gravestone records still need their original mod content to load.</summary>
    public bool HasQuarantinedRecords => quarantinedStations.Count > 0 || quarantinedGraves.Count > 0;

    // Preserve raw records that exceed current limits or fail ItemIO loading.
    private readonly List<TagCompound> quarantinedStations = new();
    private readonly List<TagCompound> quarantinedGraves = new();

    /// <summary>
    /// Detached, multi-unit ingredient reservation. Nothing is removed from live
    /// Storage Units until Commit is called; abandoning the reservation is rollback.
    /// </summary>
    public sealed class CraftingMaterialReservation
    {
        private readonly List<(StorageUnitEntity Unit, long ExpectedRevision, List<Item> Items)> stagedUnits;
        private bool committed;

        public IReadOnlyList<Item> Items { get; }

        internal CraftingMaterialReservation(
            List<(StorageUnitEntity Unit, long ExpectedRevision, List<Item> Items)> staged,
            List<Item> materials)
        {
            stagedUnits = staged;
            Items = materials;
        }

        public bool Commit()
        {
            if (committed)
                return false;

            if (!TryCommitInventorySnapshots(stagedUnits))
                return false;

            committed = true;
            return true;
        }
    }

    private sealed class WithdrawPlan
    {
        public Item Result;
        public List<(StorageUnitEntity Unit, long ExpectedRevision, List<Item> Items)> StagedUnits { get; } = new();
    }

    public override bool IsTileValidForEntity(int x, int y)
    {
        if (!WorldGen.InWorld(x, y))
            return false;

        Tile tile = Main.tile[x, y];
        return tile.HasTile
            && tile.TileType == ModContent.TileType<StorageHeartTile>()
            && tile.TileFrameX == 0
            && tile.TileFrameY == 0;
    }

    /// <summary>
    /// Installs one station item on this Heart. The caller is responsible for
    /// deciding whether the item is a supported crafting station.
    /// </summary>
    public bool TryInstallStation(Item source)
    {
        if (source.IsNull || source.IsAir || source.stack <= 0
            || Stations.Count + quarantinedStations.Count >= MaxInstalledStations
            || Stations.Any(item => !item.IsNull && !item.IsAir && item.type == source.type))
            return false;

        try
        {
            Item installed = source.Clone();
            if (installed.IsNull || installed.IsAir)
                return false;

            installed.stack = 1;
            installed.favorited = false;
            Stations.Add(installed);

            source.stack--;
            if (source.stack <= 0)
                source.TurnToAir();

            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Installs up to the remaining seven gravestone slots from a stack.</summary>
    public int TryInstallGraves(Item source)
    {
        if (source.IsNull || source.IsAir || source.stack <= 0)
            return 0;

        int count = Math.Min(RequiredGravestones - Graves.Count - quarantinedGraves.Count, source.stack);
        if (count <= 0)
            return 0;

        var staged = new List<Item>(count);
        try
        {
            for (int i = 0; i < count; i++)
            {
                Item grave = source.Clone();
                if (grave.IsNull || grave.IsAir)
                    return 0;

                grave.stack = 1;
                grave.favorited = false;
                staged.Add(grave);
            }
        }
        catch
        {
            return 0;
        }

        Graves.AddRange(staged);
        source.stack -= count;
        if (source.stack <= 0)
            source.TurnToAir();

        return count;
    }

    /// <summary>Removes one installed station and returns its complete Item data.</summary>
    public Item TryRemoveStation(int index)
    {
        if (index < 0 || index >= Stations.Count)
            return Item.New();

        try
        {
            Item result = Stations[index].Clone();
            if (result.IsNull || result.IsAir)
                return Item.New();

            Stations.RemoveAt(index);
            return result;
        }
        catch
        {
            return Item.New();
        }
    }

    /// <summary>Removes one matching gravestone and returns its complete Item data.</summary>
    public Item TryRemoveGrave(int itemType)
    {
        int index = Graves.FindIndex(item => !item.IsNull && !item.IsAir && item.type == itemType);
        if (index < 0)
            return Item.New();

        try
        {
            Item result = Graves[index].Clone();
            if (result.IsNull || result.IsAir)
                return Item.New();

            Graves.RemoveAt(index);
            return result;
        }
        catch
        {
            return Item.New();
        }
    }

    /// <summary>Resolves the live connected network from this Heart's tile position.</summary>
    public StorageNetworkResult GetNetwork()
        => StorageNetwork.Resolve(Position.X, Position.Y);

    public IReadOnlyList<StorageUnitEntity> GetStorageUnits()
    {
        StorageNetworkResult network = GetNetwork();
        return network.Valid ? network.Units : new List<StorageUnitEntity>();
    }

    public int GetTotalCapacity()
    {
        StorageNetworkResult network = GetNetwork();
        return network.Valid ? network.Capacity : 0;
    }

    public int GetUsedSlots()
    {
        StorageNetworkResult network = GetNetwork();
        return network.Valid ? network.UsedSlots : 0;
    }

    public IEnumerable<Item> GetStoredItems()
        => GetStorageUnits().SelectMany(unit => unit.Items).Where(item => !item.IsNull && !item.IsAir);

    /// <summary>Deposits across active connected units and returns the amount accepted.</summary>
    public int Deposit(Item source)
    {
        if (source.IsNull || source.IsAir || source.ModItem is StorageCoreBase)
            return 0;

        // Storage Cores contain serialized inventories and must never become
        // recursive contents of the network that they represent.
        // Deposit consumes the accepted quantity from the caller's Item, matching
        // the original Magic Storage contract. Any unaccepted remainder stays there.
        int initialStack = source.stack;
        int remaining = initialStack;
        IReadOnlyList<StorageUnitEntity> units = GetStorageUnits();

        // Admin StorageGroup.Insert performs two network-wide passes:
        // first top up every compatible stack, then allocate new slots.
        foreach (StorageUnitEntity unit in units)
        {
            if (remaining <= 0)
                break;

            int accepted = unit.TopUp(source);
            remaining -= accepted;
            source.stack = remaining;
        }

        foreach (StorageUnitEntity unit in units)
        {
            if (remaining <= 0)
                break;

            int accepted = unit.AddNewSlots(source);
            remaining -= accepted;
            source.stack = remaining;
        }

        if (remaining <= 0)
            source.TurnToAir();
        else
            source.stack = remaining;

        return initialStack - remaining;
    }

    /// <summary>
    /// Admin Transfer.DepositAll parity: deposit every non-favorited item from
    /// the main inventory range, leaving anything that does not fit untouched.
    /// </summary>
    public int DepositAllFromInventory(Player player)
    {
        if (player.IsNull || player.inventory == null)
            return 0;

        int moved = 0;
        int slotCount = Math.Min(MainInventorySlotCount, player.inventory.Length);
        for (int slot = DepositFirstSlot; slot <= Math.Min(DepositLastSlot, slotCount - 1); slot++)
        {
            Item source = player.inventory[slot];
            if (source.IsNull || source.IsAir || source.stack <= 0 || source.favorited)
                continue;

            moved += Deposit(source);
        }

        return moved;
    }

    /// <summary>
    /// Admin Transfer.QuickStack parity: only deposit inventory items whose
    /// item type already exists in the connected storage network. Exact stack
    /// compatibility and prefix handling are still enforced by Deposit.
    /// </summary>
    public int QuickStackFromInventory(Player player)
    {
        if (player.IsNull || player.inventory == null)
            return 0;

        HashSet<int> storedTypes = new(GetStoredItems()
            .Where(item => !item.IsNull && !item.IsAir)
            .Select(item => item.type));

        int moved = 0;
        int slotCount = Math.Min(MainInventorySlotCount, player.inventory.Length);
        for (int slot = DepositFirstSlot; slot <= Math.Min(DepositLastSlot, slotCount - 1); slot++)
        {
            Item source = player.inventory[slot];
            if (source.IsNull || source.IsAir || source.stack <= 0 || source.favorited
                || !storedTypes.Contains(source.type))
                continue;

            int accepted = Deposit(source);
            moved += accepted;
            if (accepted > 0)
                storedTypes.Add(source.type);
        }

        return moved;
    }

    /// <summary>
    /// Admin Transfer.SimilarStack parity. First performs exact Quick Stack,
    /// then deposits non-favorited inventory items whose category is represented
    /// in storage. The category resolver is supplied by the caller so the
    /// admin catalog's classification rules can be ported independently.
    /// </summary>
    public int SimilarStackFromInventory(Player player, Func<int, string> categoryOf)
    {
        if (player.IsNull || player.inventory == null || categoryOf == null)
            return 0;

        int moved = QuickStackFromInventory(player);
        HashSet<string> storedCategories = new(StringComparer.OrdinalIgnoreCase);

        try
        {
            foreach (Item stored in GetStoredItems())
            {
                if (stored.IsNull || stored.IsAir)
                    continue;

                string category = categoryOf(stored.type);
                if (!string.IsNullOrEmpty(category)
                    && !string.Equals(category, "Misc", StringComparison.OrdinalIgnoreCase))
                    storedCategories.Add(category);
            }
        }
        catch
        {
            // If category metadata is unavailable, retain completed exact
            // quick-stack transfers and do not risk a broader classification.
            return moved;
        }

        if (storedCategories.Count == 0)
            return moved;

        int slotCount = Math.Min(MainInventorySlotCount, player.inventory.Length);
        for (int slot = DepositFirstSlot; slot <= Math.Min(DepositLastSlot, slotCount - 1); slot++)
        {
            Item source = player.inventory[slot];
            if (source.IsNull || source.IsAir || source.stack <= 0 || source.favorited)
                continue;

            string category;
            try
            {
                category = categoryOf(source.type);
            }
            catch
            {
                continue;
            }

            if (string.IsNullOrEmpty(category)
                || string.Equals(category, "Misc", StringComparison.OrdinalIgnoreCase)
                || !storedCategories.Contains(category))
                continue;

            moved += Deposit(source);
        }

        return moved;
    }

    /// <summary>
    /// Runs the currently selected admin-style stack mode. Similar mode requires
    /// a verified item-category resolver; without one, it fails closed.
    /// </summary>
    public int StackInventoryFromPlayer(Player player, Func<int, string> categoryOf = null)
    {
        if (StorageStackMode.IsSimilar)
            return categoryOf == null ? 0 : SimilarStackFromInventory(player, categoryOf);

        return QuickStackFromInventory(player);
    }

    /// <summary>
    /// Admin Transfer.WithdrawAll parity. Each stored stack is delivered using
    /// the same inventory-first, partial-fit transaction as an ordinary take.
    /// Remaining contents stay in storage when the player's inventory fills.
    /// </summary>
    public int WithdrawAllToInventory(Player player)
    {
        if (player.IsNull || player.inventory == null)
            return 0;

        List<Item> snapshot = new();
        try
        {
            foreach (Item stored in GetStoredItems())
            {
                if (stored.IsNull || stored.IsAir || stored.stack <= 0)
                    continue;

                Item clone = stored.Clone();
                if (clone.IsNull || clone.IsAir)
                    return 0;

                snapshot.Add(clone);
            }
        }
        catch
        {
            return 0;
        }

        int moved = 0;
        int slotCount = Math.Min(MainInventorySlotCount, player.inventory.Length);
        if (slotCount <= 0)
            return 0;

        foreach (Item sample in snapshot)
        {
            while (!sample.IsNull && !sample.IsAir && sample.stack > 0)
            {
                int amount = Math.Min(
                    Math.Min(sample.stack, Math.Max(1, sample.maxStack)),
                    GetInventoryRoom(sample, player, slotCount));
                if (amount <= 0 || !TryWithdrawToInventory(player, sample, amount))
                    break;

                sample.stack -= amount;
                moved += amount;
            }
        }

        return moved;
    }

    /// <summary>
    /// Extracts up to one Item stack from the active network and returns it to the
    /// caller. The caller becomes responsible for delivering the returned Item.
    /// </summary>
    public Item Withdraw(Item lookFor, int amount, bool keepOneIfFavorite = false)
    {
        if (!TryCreateWithdrawPlan(lookFor, amount, keepOneIfFavorite, out WithdrawPlan plan))
            return Item.New();

        if (!CommitWithdrawPlan(plan))
            return Item.New();

        return plan.Result;
    }

    /// <summary>
    /// Withdraws directly into the player's 50 main inventory slots. Existing
    /// compatible stacks are topped up before empty slots are used. If the whole
    /// extracted stack cannot fit, neither the inventory nor storage is changed.
    /// Coins/ammo slots and the mouse cursor are intentionally not included.
    /// </summary>
    public bool TryWithdrawToInventory(Player player, Item lookFor, int amount, bool keepOneIfFavorite = false)
    {
        if (player.IsNull || lookFor.IsNull || lookFor.IsAir || amount <= 0)
            return false;

        var inventory = player.inventory;
        int slotCount = Math.Min(MainInventorySlotCount, inventory.Length);
        if (slotCount <= 0)
            return false;

        // Admin Transfer.Withdraw caps extraction to the actual room in the
        // player's inventory. Do not reject a partial fit merely because the
        // requested stack is larger than the remaining inventory space.
        int inventoryRoom = GetInventoryRoom(lookFor, player, slotCount);
        if (inventoryRoom <= 0)
            return false;

        amount = Math.Min(amount, inventoryRoom);
        if (!TryCreateWithdrawPlan(lookFor, amount, keepOneIfFavorite, out WithdrawPlan plan))
            return false;

        Item[] stagedInventory = new Item[slotCount];
        bool[] changedSlots = new bool[slotCount];
        int remaining;

        try
        {
            // Clone occupied slots. No live player inventory entry is touched
            // while stack hooks and all capacity checks are still running.
            for (int i = 0; i < slotCount; i++)
            {
                Item current = inventory[i];
                if (current.IsNull || current.IsAir)
                    continue;

                Item clone = current.Clone();
                if (clone.IsNull || clone.IsAir)
                    throw new InvalidOperationException("Failed to clone a player inventory item.");

                stagedInventory[i] = clone;
            }

            Item source = plan.Result.Clone();
            if (source.IsNull || source.IsAir || source.stack <= 0)
                throw new InvalidOperationException("Failed to clone the staged withdrawal.");

            remaining = source.stack;

            // First fill compatible existing stacks, preserving their own metadata.
            for (int i = 0; i < slotCount && remaining > 0; i++)
            {
                Item destination = stagedInventory[i];
                if (destination.IsNull || destination.IsAir
                    || destination.stack >= destination.maxStack
                    || !StorageItemStacking.SameIdentity(destination, source))
                    continue;

                int planned = Math.Min(remaining, destination.maxStack - destination.stack);
                if (planned <= 0)
                    continue;

                ItemLoader.StackItems(
                    destination,
                    source,
                    out int transferred,
                    infiniteSource: true,
                    numToTransfer: planned);

                if (transferred < 0 || transferred > planned)
                    throw new InvalidOperationException("Native inventory stack hook returned an invalid transfer count.");

                if (transferred <= 0)
                    continue;

                source.stack -= transferred;
                remaining -= transferred;
                changedSlots[i] = true;
            }

            // Then allocate new stacks in empty main-inventory slots.
            for (int i = 0; i < slotCount && remaining > 0; i++)
            {
                Item current = inventory[i];
                if (!current.IsNull && !current.IsAir)
                    continue;

                Item destination = source.Clone();
                if (destination.IsNull || destination.IsAir)
                    throw new InvalidOperationException("Failed to clone a new inventory stack.");

                int transfer = Math.Min(remaining, Math.Max(1, destination.maxStack));
                destination.stack = transfer;
                stagedInventory[i] = destination;
                changedSlots[i] = true;
                remaining -= transfer;
            }
        }
        catch
        {
            // All item mutations so far are on detached clones. Storage and the
            // player's live inventory are still unchanged.
            return false;
        }

        // Full inventory: discard the detached plan, leaving storage untouched.
        if (remaining > 0)
            return false;

        // Direct GameArray slot writes do not invoke item hooks. The storage commit
        // below is a sequence of inventory-list reference swaps with guarded framing.
        // Keep commit operations outside the staging catch so an unexpected commit
        // failure is never misreported as a clean rollback.
        if (!CommitWithdrawPlan(plan))
            return false;

        for (int i = 0; i < slotCount; i++)
        {
            if (changedSlots[i])
                inventory[i] = stagedInventory[i];
        }

        return true;
    }

    private static int GetInventoryRoom(Item lookFor, Player player, int slotCount)
    {
        int room = 0;
        var inventory = player.inventory;
        try
        {
            for (int i = 0; i < slotCount; i++)
            {
                Item current = inventory[i];
                if (current.IsNull || current.IsAir)
                {
                    room += Math.Max(1, lookFor.maxStack);
                    continue;
                }

                if (current.stack < current.maxStack
                    && StorageItemStacking.SameIdentity(current, lookFor))
                    room += Math.Max(0, current.maxStack - current.stack);
            }
        }
        catch
        {
            // If item identity or stack hooks fail, fail closed before storage changes.
            return 0;
        }

        return room;
    }

    private bool TryCreateWithdrawPlan(Item lookFor, int amount, bool keepOneIfFavorite, out WithdrawPlan plan)
    {
        plan = null;
        if (lookFor.IsNull || lookFor.IsAir || amount <= 0)
            return false;

        StorageNetworkResult network = GetNetwork();
        if (!network.Valid)
            return false;

        amount = Math.Min(amount, Math.Max(1, lookFor.maxStack));
        var stagedPlan = new WithdrawPlan();
        Item result = default;
        int remaining = amount;

        try
        {
            foreach (StorageUnitEntity unit in network.Units)
            {
                if (remaining <= 0)
                    break;

                long revision = unit.InventoryRevision;
                List<Item> stagedItems = new(unit.Items.Count);
                foreach (Item stored in unit.Items)
                {
                    if (stored.IsNull || stored.IsAir)
                        return false;

                    Item clone = stored.Clone();
                    if (clone.IsNull || clone.IsAir)
                        return false;

                    stagedItems.Add(clone);
                }

                bool changed = false;
                for (int i = stagedItems.Count - 1; i >= 0 && remaining > 0; i--)
                {
                    Item stored = stagedItems[i];
                    if (!StorageItemStacking.SameIdentity(lookFor, stored))
                        continue;

                    int available = stored.stack;
                    if (keepOneIfFavorite && stored.favorited && available > 0)
                        available--;

                    if (available <= 0)
                        continue;

                    int allowedFromThisItem = available;
                    if (result.IsNull)
                    {
                        result = stored.Clone();
                        if (result.IsNull || result.IsAir)
                            throw new InvalidOperationException("Failed to clone withdrawn item.");

                        // Seed the result with one item. Subsequent quantities use
                        // BunnyLoader's native stack operation and its stack hooks.
                        result.stack = 1;
                        stored.stack--;
                        remaining--;
                        allowedFromThisItem--;
                        changed = true;

                        if (stored.stack <= 0)
                        {
                            stagedItems.RemoveAt(i);
                            continue;
                        }
                    }

                    int room = Math.Max(0, result.maxStack - result.stack);
                    int planned = Math.Min(remaining, Math.Min(allowedFromThisItem, Math.Min(stored.stack, room)));
                    if (planned <= 0)
                        continue;

                    ItemLoader.StackItems(
                        result,
                        stored,
                        out int transferred,
                        infiniteSource: true,
                        numToTransfer: planned);

                    if (transferred < 0 || transferred > planned)
                        throw new InvalidOperationException("Native stack hook returned an invalid transfer count.");

                    if (transferred <= 0)
                        continue;

                    stored.stack -= transferred;
                    remaining -= transferred;
                    changed = true;

                    if (stored.stack <= 0)
                        stagedItems.RemoveAt(i);
                }

                if (unit.InventoryRevision != revision)
                    return false;

                if (changed)
                    stagedPlan.StagedUnits.Add((unit, revision, stagedItems));
            }

            if (result.IsNull || result.IsAir || result.stack <= 0)
                return false;

            stagedPlan.Result = result;
            plan = stagedPlan;
            return true;
        }
        catch
        {
            // Before commit, all mutations exist only in detached snapshots.
            return false;
        }
    }

    private static bool CommitWithdrawPlan(WithdrawPlan plan)
        => TryCommitInventorySnapshots(plan.StagedUnits);

    /// <summary>
    /// Validates a complete set of detached unit snapshots, then applies them
    /// as one main-thread transaction. Duplicate unit entries are rejected so
    /// a unit cannot invalidate its own expected revision mid-commit.
    /// </summary>
    internal static bool TryCommitInventorySnapshots(
        IReadOnlyList<(StorageUnitEntity Unit, long ExpectedRevision, List<Item> Items)> stagedUnits)
    {
        if (stagedUnits == null || stagedUnits.Count == 0)
            return false;

        var seen = new HashSet<StorageUnitEntity>();
        foreach (var staged in stagedUnits)
        {
            if (staged.Unit == null || staged.Items == null || !seen.Add(staged.Unit)
                || !staged.Unit.CanCommitInventorySnapshot(staged.ExpectedRevision))
                return false;
        }

        // CommitInventorySnapshot is deliberately non-throwing after validation:
        // it swaps the list reference, increments revision, and contains frame errors.
        foreach (var staged in stagedUnits)
        {
            if (!staged.Unit.CommitInventorySnapshot(staged.ExpectedRevision, staged.Items))
                throw new InvalidOperationException(
                    "A Storage Unit changed during a synchronous inventory transaction.");
        }

        return true;
    }

    /// <summary>
    /// Plans ingredient extraction across every active Storage Unit in the
    /// connected network. The returned items are detached clones. The live
    /// storage remains unchanged until reservation.Commit() is called.
    /// A connected Crafting Unit is required.
    /// </summary>
    public bool TryReserveCraftingMaterials(
        IReadOnlyDictionary<int, int> requirements,
        out CraftingMaterialReservation reservation)
    {
        reservation = null;
        if (requirements == null || requirements.Count == 0)
            return false;

        foreach (var requirement in requirements)
            if (requirement.Key <= 0 || requirement.Value <= 0)
                return false;

        StorageNetworkResult network = GetNetwork();
        if (!network.Valid || network.CraftingUnits.Count == 0 || network.Units.Count == 0)
            return false;

        var stagedByUnit = new Dictionary<StorageUnitEntity, List<Item>>();
        var stagedRevisions = new Dictionary<StorageUnitEntity, long>();
        var dirtyUnits = new HashSet<StorageUnitEntity>();
        var changedUnits = new List<(StorageUnitEntity Unit, List<Item> Items)>();
        var extracted = new List<Item>();

        try
        {
            foreach (var requirement in requirements.OrderBy(entry => entry.Key))
            {
                int remaining = requirement.Value;

                foreach (StorageUnitEntity unit in network.Units)
                {
                    if (remaining <= 0)
                        break;

                    if (!stagedByUnit.TryGetValue(unit, out List<Item> stagedItems))
                    {
                        long revision = unit.InventoryRevision;
                        stagedItems = new List<Item>(unit.Items.Count);
                        foreach (Item stored in unit.Items)
                        {
                            if (stored.IsNull || stored.IsAir || stored.stack <= 0)
                                return false;

                            Item clone = stored.Clone();
                            if (clone.IsNull || clone.IsAir)
                                throw new InvalidOperationException("Failed to clone a Storage Unit item.");

                            stagedItems.Add(clone);
                        }

                        if (unit.InventoryRevision != revision)
                            return false;

                        stagedByUnit.Add(unit, stagedItems);
                        stagedRevisions.Add(unit, revision);
                    }

                    for (int i = stagedItems.Count - 1; i >= 0 && remaining > 0; i--)
                    {
                        Item stored = stagedItems[i];
                        if (stored.type != requirement.Key)
                            continue;

                        int take = Math.Min(remaining, stored.stack);
                        if (take <= 0)
                            continue;

                        Item material = stored.Clone();
                        if (material.IsNull || material.IsAir)
                            throw new InvalidOperationException("Failed to clone a crafting ingredient.");

                        material.stack = take;
                        extracted.Add(material);

                        stored.stack -= take;
                        dirtyUnits.Add(unit);
                        remaining -= take;
                        if (stored.stack <= 0)
                            stagedItems.RemoveAt(i);
                    }
                }

                if (remaining > 0)
                    return false;
            }

            foreach (var unit in network.Units)
                if (dirtyUnits.Contains(unit) && stagedByUnit.TryGetValue(unit, out List<Item> stagedItems))
                    changedUnits.Add((unit, stagedRevisions[unit], stagedItems));

            if (extracted.Count == 0 || changedUnits.Count == 0)
                return false;

            reservation = new CraftingMaterialReservation(changedUnits, extracted);
            return true;
        }
        catch
        {
            // All work is on detached Item clones. A failed plan has no live effect.
            reservation = null;
            return false;
        }
    }

    public override void SaveData(TagCompound tag)
    {
        tag["schema"] = 3;
        tag["stations"] = Stations.Where(item => !item.IsNull && !item.IsAir).Select(ItemIO.Save).ToList();
        tag["graves"] = Graves.Where(item => !item.IsNull && !item.IsAir).Select(ItemIO.Save).ToList();
        tag["recovery_stations"] = quarantinedStations.ToList();
        tag["recovery_graves"] = quarantinedGraves.ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        // Storage contents are saved by each StorageUnitEntity, not duplicated here.
        Stations.Clear();
        Graves.Clear();
        quarantinedStations.Clear();
        quarantinedGraves.Clear();

        LoadRecoveryItems(tag, "recovery_stations", quarantinedStations);
        LoadRecoveryItems(tag, "recovery_graves", quarantinedGraves);
        LoadItems(tag, "stations", Stations, quarantinedStations);
        LoadItems(tag, "graves", Graves, quarantinedGraves);
    }

    private static void LoadRecoveryItems(TagCompound tag, string key, List<TagCompound> destination)
    {
        if (!tag.ContainsKey(key))
            return;

        try
        {
            foreach (TagCompound savedItem in tag.GetList<TagCompound>(key))
                destination.Add(savedItem);
        }
        catch
        {
            // A malformed recovery container cannot be reconstructed safely.
        }
    }

    private static void LoadItems(
        TagCompound tag,
        string key,
        List<Item> destination,
        List<TagCompound> quarantine)
    {
        if (!tag.ContainsKey(key))
            return;

        try
        {
            foreach (TagCompound savedItem in tag.GetList<TagCompound>(key))
            {
                try
                {
                    Item item = ItemIO.Load(savedItem);
                    if (item.IsNull || item.IsAir || item.stack <= 0)
                    {
                        quarantine.Add(savedItem);
                        continue;
                    }

                    destination.Add(item);
                }
                catch
                {
                    // Preserve the raw record for a later compatible loader/mod version.
                    quarantine.Add(savedItem);
                }
            }
        }
        catch
        {
            // A malformed list container cannot be safely enumerated.
        }
    }
}
