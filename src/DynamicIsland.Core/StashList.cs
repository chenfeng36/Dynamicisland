namespace DynamicIsland.Core;

/// <summary>A stashed window entry in the session-scoped stash list.</summary>
public sealed record StashedWindow(
    IntPtr Handle,
    string Title,
    string ProcessName,
    string ProcessPath,
    DateTimeOffset AddedAt);

/// <summary>
/// Session-scoped, in-memory collection of stashed windows. Entries are unique by
/// window handle; re-adding refreshes the title and moves the entry to the front.
/// </summary>
public sealed class StashList
{
    private readonly List<StashedWindow> _entries = [];

    public int Count => _entries.Count;

    /// <summary>Snapshot ordered newest-first.</summary>
    public IReadOnlyList<StashedWindow> Snapshot => _entries.ToArray();

    public bool TryAdd(WindowInfo info, DateTimeOffset addedAt)
    {
        var existing = _entries.FirstOrDefault(e => e.Handle == info.Handle);
        if (existing is not null)
        {
            _entries.Remove(existing);
            _entries.Insert(0, existing with { Title = info.Title, ProcessName = info.ProcessName, ProcessPath = info.ProcessPath, AddedAt = addedAt });
            return false;
        }

        _entries.Insert(0, new StashedWindow(info.Handle, info.Title, info.ProcessName, info.ProcessPath, addedAt));
        return true;
    }

    public bool Contains(IntPtr handle) => _entries.Any(e => e.Handle == handle);

    public StashedWindow? Find(IntPtr handle) => _entries.FirstOrDefault(e => e.Handle == handle);

    public bool Remove(IntPtr handle)
    {
        var entry = Find(handle);
        return entry is not null && _entries.Remove(entry);
    }

    /// <summary>Updates an entry's title in place, preserving its position and added time.</summary>
    public bool UpdateTitle(IntPtr handle, string title)
    {
        var index = _entries.FindIndex(e => e.Handle == handle);
        if (index < 0 || _entries[index].Title == title)
        {
            return false;
        }

        _entries[index] = _entries[index] with { Title = title };
        return true;
    }

    /// <summary>Removes every entry matching the predicate; returns how many were removed.</summary>
    public int RemoveWhere(Func<StashedWindow, bool> predicate) =>
        _entries.RemoveAll(e => predicate(e));

    public void Clear() => _entries.Clear();
}
