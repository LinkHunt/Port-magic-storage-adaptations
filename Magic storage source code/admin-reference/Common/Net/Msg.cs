namespace UnifiedStorage.Common.Net;

/// <summary>First byte of every packet this mod sends.</summary>
public enum Msg : byte
{
    // Client to server. Every request starts with an int request id, which the answer repeats.
    Open = 1,          // x, y, remote, subscribe: answered by a Snapshot (or a failed Reply). Subscribers get a new Snapshot whenever the network changes.
    Close = 2,         // stop sending snapshots
    Refresh = 3,       // send the snapshot again
    Deposit = 4,       // x, y, stacks: answered by the stacks that did not fit
    Withdraw = 5,      // x, y, stacks: answered by the stacks taken out
    CraftTake = 6,     // x, y, stacks: ingredients to remove from the network, all or nothing
    Install = 7,       // x, y, kind (0 station, 1 gravestone), item id, count: answered by how many were installed
    RemoveStation = 8, // x, y, kind, item id
    UnitUpgrade = 9,   // x, y, upgrade item name
    UnitToggle = 10,   // x, y
    UnitExtract = 11,  // x, y: answered by the core tier and its stacks
    UnitPour = 12,     // x, y, stacks
    LinkRemote = 13,   // x, y of a Remote Access block, heart x, y

    // Server to client
    Reply = 64,        // request id, ok, text, then whatever the request returns
    Snapshot = 65,     // one chunk of a network snapshot
}
