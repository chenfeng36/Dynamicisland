using DynamicIsland.Core;

namespace DynamicIsland.Core.Tests;

public sealed class FakeWindowController : IWindowController
{
    public WindowInfo? Foreground { get; set; }
    public List<IntPtr> Minimized { get; } = [];
    public List<IntPtr> Restored { get; } = [];
    public List<IntPtr> Focused { get; } = [];
    public List<IntPtr> Closed { get; } = [];
    public Func<IntPtr, bool> IsAlive { get; set; } = _ => true;
    public Func<IntPtr, string>? TitleLookup { get; set; }

    public WindowInfo? GetForegroundWindow() => Foreground;

    public void Minimize(IntPtr handle) => Minimized.Add(handle);

    public void Restore(IntPtr handle) => Restored.Add(handle);

    public void Focus(IntPtr handle) => Focused.Add(handle);

    public void Close(IntPtr handle) => Closed.Add(handle);

    public bool IsWindowAlive(IntPtr handle) => IsAlive(handle);

    public string GetWindowTitle(IntPtr handle) =>
        TitleLookup?.Invoke(handle) ?? string.Empty;

    public IntPtr GetWindowIcon(string processPath) => IntPtr.Zero;
}

