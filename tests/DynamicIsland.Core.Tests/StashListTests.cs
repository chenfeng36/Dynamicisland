using DynamicIsland.Core;

namespace DynamicIsland.Core.Tests;

public class StashListTests
{
    private static WindowInfo Info(int handle, string title = "Window") =>
        new(
            Handle: (IntPtr)handle,
            Title: title,
            ClassName: "Standard",
            ProcessName: "app.exe",
            ProcessPath: @"C:\app.exe",
            IsVisible: true,
            IsToolWindow: false);

    [Fact]
    public void Add_is_idempotent_by_handle()
    {
        var list = new StashList();
        var now = DateTimeOffset.UtcNow;

        list.TryAdd(Info(1), now);
        list.TryAdd(Info(1, "Renamed"), now.AddSeconds(1));

        Assert.Equal(1, list.Count);
    }

    [Fact]
    public void Readding_existing_handle_updates_title_and_moves_to_front()
    {
        var list = new StashList();
        var now = DateTimeOffset.UtcNow;
        list.TryAdd(Info(1, "A"), now);
        list.TryAdd(Info(2, "B"), now.AddSeconds(1));

        list.TryAdd(Info(1, "A renamed"), now.AddSeconds(2));

        var snapshot = list.Snapshot;
        Assert.Equal(2, snapshot.Count);
        Assert.Equal("A renamed", snapshot[0].Title);
        Assert.Equal((IntPtr)2, snapshot[1].Handle);
    }

    [Fact]
    public void Snapshot_is_newest_first()
    {
        var list = new StashList();
        var now = DateTimeOffset.UtcNow;

        list.TryAdd(Info(1, "First"), now);
        list.TryAdd(Info(2, "Second"), now.AddSeconds(1));

        Assert.Equal(new[] { "Second", "First" }, list.Snapshot.Select(e => e.Title));
    }

    [Fact]
    public void RemoveWhere_drops_dead_entries()
    {
        var list = new StashList();
        var now = DateTimeOffset.UtcNow;
        list.TryAdd(Info(1), now);
        list.TryAdd(Info(2), now.AddSeconds(1));

        var removed = list.RemoveWhere(e => e.Handle == (IntPtr)1);

        Assert.Equal(1, removed);
        Assert.Single(list.Snapshot);
        Assert.Equal((IntPtr)2, list.Snapshot[0].Handle);
    }

    [Fact]
    public void Contains_reports_membership_by_handle()
    {
        var list = new StashList();
        list.TryAdd(Info(7), DateTimeOffset.UtcNow);

        Assert.True(list.Contains((IntPtr)7));
        Assert.False(list.Contains((IntPtr)8));
    }
}

