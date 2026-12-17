namespace magicstoragerework.Storage;

/// <summary>
/// Manual Quick Stack / Similar Stack mode, matching the admin reference.
/// The UI can toggle this state without owning transfer rules.
/// </summary>
public static class StorageStackMode
{
    private static bool similar;

    public static bool FollowsGame => false;
    public static bool IsSimilar => similar;

    public static bool ToggleSimilar() => similar = !similar;
}
