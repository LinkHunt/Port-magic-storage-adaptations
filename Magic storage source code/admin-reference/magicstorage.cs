using System.IO;
using Terraria.ModLoader;
using UnifiedStorage.Common.Net;

namespace UnifiedStorage;

public class UnifiedStorage : Mod
{
    public override void HandlePacket(BinaryReader reader, int whoAmI) => StorageNet.Receive(reader, whoAmI);
}
