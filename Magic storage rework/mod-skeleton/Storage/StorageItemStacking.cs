using System;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace magicstoragerework.Storage;

/// <summary>
/// Conservative stack compatibility for persistent storage. Vanilla Item.CanStack
/// dispatches BunnyLoader ModItem/GlobalItem CanStack hooks when installed; ItemIO
/// data must also match so custom state is never silently merged with different state.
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

        // Item.CanStack is the vanilla entry point; BunnyLoader's ItemStackHooks
        // dispatch ModItem/GlobalItem CanStack hooks from that call when installed.
        if (!Item.CanStack(destination, source))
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

    public static byte[] GetIdentity(Item item)
    {
        Item snapshot = item.Clone();
        snapshot.stack = 1;
        snapshot.favorited = false;

        using MemoryStream stream = new();
        TagIO.ToStream(ItemIO.Save(snapshot), stream, false);
        return stream.ToArray();
    }
}
