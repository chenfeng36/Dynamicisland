using DynamicIsland.Core;

namespace DynamicIsland.Core.Tests;

public class IslandSessionTests
{
    private static WindowInfo Info(
        int handle,
        string title = "Window",
        string className = "Standard",
        bool isVisible = true,
        bool isToolWindow = false) =>
        new(
            Handle: (IntPtr)handle,
            Title: title,
            ClassName: className,
            ProcessName: "app.exe",
            ProcessPath: @"C:\app.exe",
            IsVisible: isVisible,
            IsToolWindow: isToolWindow);

    private static IslandSession Session(
        FakeWindowController windows,
        IntPtr selfHandle = default) =>
        new(windows, selfHandle);

    [Fact]
    public void Stash_minimizes_foreground_and_adds_one_entry()
    {
        var windows = new FakeWindowController { Foreground = Info(1, "My Window") };
        var session = Session(windows);

        session.StashForeground();

        Assert.Equal([(IntPtr)1], windows.Minimized);
        Assert.Single(session.Entries.Snapshot);
        Assert.Equal("My Window", session.Entries.Snapshot[0].Title);
    }

    [Fact]
    public void Stash_does_not_add_entry_when_minimize_fails()
    {
        var windows = new FakeWindowController
        {
            Foreground = Info(1),
            MinimizeSucceeds = false,
        };
        var session = Session(windows);

        var stashed = session.StashForeground();

        Assert.False(stashed);
        Assert.Empty(session.Entries.Snapshot);
    }

    [Fact]
    public void Stash_does_nothing_when_there_is_no_foreground_window()
    {
        var windows = new FakeWindowController { Foreground = null };
        var session = Session(windows);

        session.StashForeground();

        Assert.Empty(windows.Minimized);
        Assert.Empty(session.Entries.Snapshot);
    }

    [Fact]
    public void Stash_skips_excluded_windows_without_minimizing()
    {
        var windows = new FakeWindowController { Foreground = Info(1, className: "Shell_TrayWnd") };
        var session = Session(windows);

        session.StashForeground();

        Assert.Empty(windows.Minimized);
        Assert.Empty(session.Entries.Snapshot);
    }

    [Fact]
    public void Stash_never_stashes_the_island_itself()
    {
        var self = (IntPtr)77;
        var windows = new FakeWindowController { Foreground = Info(handle: 77) };
        var session = Session(windows, selfHandle: self);

        session.StashForeground();

        Assert.Empty(windows.Minimized);
        Assert.Empty(session.Entries.Snapshot);
    }

    [Fact]
    public void Restore_restores_focuses_and_removes_entry()
    {
        var windows = new FakeWindowController { Foreground = Info(1) };
        var session = Session(windows);
        session.StashForeground();
        windows.Minimized.Clear();

        var restored = session.Restore((IntPtr)1);

        Assert.True(restored);
        Assert.Equal([(IntPtr)1], windows.Restored);
        Assert.Equal([(IntPtr)1], windows.Focused);
        Assert.Empty(session.Entries.Snapshot);
    }

    [Fact]
    public void Restore_unknown_handle_is_a_no_op()
    {
        var session = Session(new FakeWindowController());

        Assert.False(session.Restore((IntPtr)404));
    }

    [Fact]
    public void Restore_all_restores_every_entry_and_clears_list()
    {
        var windows = new FakeWindowController();
        var session = Session(windows);
        windows.Foreground = Info(1);
        session.StashForeground();
        windows.Foreground = Info(2);
        session.StashForeground();

        session.RestoreAll();

        Assert.Equal([(IntPtr)1, (IntPtr)2], windows.Restored.OrderBy(h => h.ToInt64()));
        Assert.Empty(session.Entries.Snapshot);
    }

    [Fact]
    public void Unstash_removes_entry_without_touching_window()
    {
        var windows = new FakeWindowController();
        var session = Session(windows);
        windows.Foreground = Info(1);
        session.StashForeground();

        session.Unstash((IntPtr)1);

        Assert.Empty(session.Entries.Snapshot);
        Assert.Empty(windows.Restored);
        Assert.Empty(windows.Closed);
    }

    [Fact]
    public void Close_closes_window_and_removes_entry()
    {
        var windows = new FakeWindowController();
        var session = Session(windows);
        windows.Foreground = Info(1);
        session.StashForeground();

        session.Close((IntPtr)1);

        Assert.Equal([(IntPtr)1], windows.Closed);
        Assert.Empty(session.Entries.Snapshot);
    }

    [Fact]
    public void Refresh_removes_dead_entries()
    {
        var windows = new FakeWindowController { IsAlive = h => h != (IntPtr)1 };
        var session = Session(windows);
        windows.Foreground = Info(1);
        session.StashForeground();
        windows.Foreground = Info(2);
        session.StashForeground();

        session.Refresh();

        Assert.Single(session.Entries.Snapshot);
        Assert.Equal((IntPtr)2, session.Entries.Snapshot[0].Handle);
    }

    [Fact]
    public void Refresh_updates_changed_titles()
    {
        var windows = new FakeWindowController { TitleLookup = _ => "New title" };
        var session = Session(windows);
        windows.Foreground = Info(1, "Old title");
        session.StashForeground();

        session.Refresh();

        Assert.Equal("New title", session.Entries.Snapshot[0].Title);
    }

    [Fact]
    public void Refresh_preserves_order_when_titles_change()
    {
        var windows = new FakeWindowController
        {
            TitleLookup = handle => handle == (IntPtr)1 ? "A renamed" : "B",
        };
        var session = Session(windows);
        windows.Foreground = Info(1, "A");
        session.StashForeground();
        windows.Foreground = Info(2, "B");
        session.StashForeground();

        session.Refresh();

        Assert.Equal(new[] { "B", "A renamed" }, session.Entries.Snapshot.Select(e => e.Title));
    }
}
