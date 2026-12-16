using System;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace magicstoragerework.Storage;

/// <summary>
/// Conservative stack compatibility matching Magic Storage's default rule:
/// BunnyLoader ItemLoader.CanStack hooks must allow the merge and normalized
/// full ItemIO data must match, including ModItem/GlobalItem custom state.
/// </summary>
internal static class StorageItemStacking
{
    public static bool CanCombine(Item destination, Item source)
    {
        if (destination == null || source == null
            || destination.IsAir || source.IsAir
            || destination.stack >= destination.maxStack
            || destination.type != source.type
            || destination.prefix != source.prefix)
            return false;

        return SameIdentity(destination, source);
    }

    /// <summary>
    /// Tests whether two Items represent the same stack identity without requiring
    /// the destination to have free stack capacity. Used for extraction matching.
    /// </summary>
    public static bool SameIdentity(Item first, Item second)
    {
        if (first == null || second == null
            || first.IsAir || second.IsAir
            || first.type != second.type
            || first.prefix != second.prefix)
            return false;

        // Matches original Magic Storage's StorageAggregator default path.
        if (!ItemLoader.CanStack(first, second))
            return false;

        try
        {
            return GetIdentity(first).SequenceEqual(GetIdentity(second));
        }
        catch
        {
            // If an item's custom save data cannot be compared, do not merge it.
            return false;
        }
    }

    private static byte[] GetIdentity(Item item)
    {
        Item snapshot = item.Clone();
        snapshot.stack = 1;
        snapshot.favorited = false;

        using MemoryStream stream = new();
        TagIO.ToStream(ItemIO.Save(snapshot), stream, false);
        return stream.ToArray();
    }
}
