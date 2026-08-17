namespace DynamicIsland.Core;

/// <summary>
/// Decides which windows the island must never stash: itself, invisible windows,
/// tool-window accessories, and desktop/taskbar shell surfaces.
/// </summary>
public static class WindowExclusionRules
{
    private static readonly HashSet<string> ShellClasses =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Progman",        // desktop
            "WorkerW",        // desktop worker
            "Shell_TrayWnd",  // taskbar
        };

    public static bool ShouldExclude(WindowInfo window, IntPtr selfHandle) =>
        window.Handle == selfHandle
        || !window.IsVisible
        || window.IsToolWindow
        || ShellClasses.Contains(window.ClassName);
}

