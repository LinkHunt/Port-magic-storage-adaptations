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

        // Matches original Magic Storage's StorageAggregator default path.
        if (!ItemLoader.CanStack(destination, source))
            return false;

        try
        {
            return GetIdentity(destination).SequenceEqual(GetIdentity(source));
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
