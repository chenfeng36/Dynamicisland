namespace DynamicIsland.Core;

/// <summary>A snapshot of a top-level window, produced by the window controller seam.</summary>
public sealed record WindowInfo(
    IntPtr Handle,
    string Title,
    string ClassName,
    string ProcessName,
    string ProcessPath,
    bool IsVisible,
    bool IsToolWindow);

