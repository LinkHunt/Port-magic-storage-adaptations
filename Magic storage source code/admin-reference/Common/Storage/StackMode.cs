namespace UnifiedStorage.Common.Storage;

/// <summary>
/// "Similar stack" toggle. This game build has no flag to follow,
/// so it is a plain manual toggle driven by the Quick stack button's long press.
/// </summary>
public static class StackMode
{
    static bool manual;
    public static bool FollowsGame => false;
    public static bool IsSimilar => manual;
    public static bool ToggleSimilar() => manual = !manual;
}
