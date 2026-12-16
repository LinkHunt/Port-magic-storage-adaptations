using Terraria;
using Terraria.ID;

namespace UnifiedStorage.Common.Net;

/// <summary>
/// What this copy of the game is in a multiplayer session.
/// On the phone the host plays too, so its netMode is 3 (server and client at once): never compare netMode with NetmodeID.Server.
/// </summary>
public static class NetRole
{
    /// <summary>A player who joined someone else's world (netMode 1). The world and the storage live on the host.</summary>
    public static bool RemoteClient => Main.netMode == NetmodeID.MultiplayerClient;

    /// <summary>This copy owns the world and answers other players: the phone host (3) or a dedicated server (2).</summary>
    public static bool Serves => (Main.netMode & NetmodeID.Server) != 0;

    /// <summary>Single player, or a host that plays: storage can be changed directly, with no request to anyone.</summary>
    public static bool Direct => !RemoteClient;
}
