namespace DynamicIsland.Core;

/// <summary>
/// Session logic tying the stash list to the window controller seam. The list is
/// deliberately in-memory only; restarting the app clears it.
/// </summary>
public sealed class IslandSession
{
    private readonly IWindowController _windows;
    private readonly IntPtr _selfHandle;
    private readonly Func<DateTimeOffset> _now;

    public IslandSession(IWindowController windows, IntPtr selfHandle, Func<DateTimeOffset>? now = null)
    {
        _windows = windows;
        _selfHandle = selfHandle;
        _now = now ?? (() => DateTimeOffset.UtcNow);
    }

    public StashList Entries { get; } = new();

    /// <summary>Stashes the foreground window unless it is excluded. Returns true when a window was stashed.</summary>
    public bool StashForeground()
    {
        var foreground = _windows.GetForegroundWindow();
        if (foreground is null || WindowExclusionRules.ShouldExclude(foreground, _selfHandle))
        {
            return false;
        }

        _windows.Minimize(foreground.Handle);
        Entries.TryAdd(foreground, _now());
        return true;
    }

    public bool Restore(IntPtr handle)
    {
        if (!Entries.Remove(handle))
        {
            return false;
        }

        _windows.Restore(handle);
        _windows.Focus(handle);
        return true;
    }

    public void RestoreAll()
    {
        var entries = Entries.Snapshot;
        foreach (var entry in entries)
        {
            _windows.Restore(entry.Handle);
        }

        if (entries.Count > 0)
        {
            _windows.Focus(entries[0].Handle);
        }

        Entries.Clear();
    }

    /// <summary>Removes the entry without touching the window state.</summary>
    public void Unstash(IntPtr handle) => Entries.Remove(handle);

    /// <summary>Asks the window to close and removes its entry.</summary>
    public void Close(IntPtr handle)
    {
        if (!Entries.Remove(handle))
        {
            return;
        }

        _windows.Close(handle);
    }

    /// <summary>Drops entries whose windows are gone and refreshes titles.</summary>
    public void Refresh()
    {
        Entries.RemoveWhere(entry => !_windows.IsWindowAlive(entry.Handle));

        foreach (var entry in Entries.Snapshot)
        {
            var title = _windows.GetWindowTitle(entry.Handle);
            if (!string.IsNullOrEmpty(title) && title != entry.Title)
            {
                Entries.TryAdd(
                    new WindowInfo(entry.Handle, title, "Unknown", entry.ProcessName, entry.ProcessPath, true, false),
                    entry.AddedAt);
            }
        }
    }
}
