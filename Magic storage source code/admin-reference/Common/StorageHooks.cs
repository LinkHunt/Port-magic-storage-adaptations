using System;

namespace UnifiedStorage.Common;

/// <summary>Late-bound callbacks so config code does not depend on the UI classes.</summary>
public static class StorageHooks
{
    /// <summary>Set by the UI: re-apply layout after a config change.</summary>
    public static Action Relayout;

    /// <summary>Set by the UI: reset saved button positions for a tab ("storage", "crafting", "stations") or all when null.</summary>
    public static Action<string> ResetLayout;
}
