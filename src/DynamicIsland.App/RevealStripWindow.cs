using System.Windows;
using System.Windows.Media;
using DynamicIsland.Core;

namespace DynamicIsland.App;

/// <summary>
/// A nearly invisible, topmost strip at the top-center of the work area. It is
/// shown only while the island is auto-hidden and fires when the mouse reaches
/// the reveal zone, so no global mouse hook is needed.
/// </summary>
internal sealed class RevealStripWindow : Window
{
    public event Action? RevealRequested;

    public RevealStripWindow()
    {
        Width = IslandGeometry.RevealZoneWidth;
        Height = IslandGeometry.RevealZoneDepth;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x01, 0x00, 0x00, 0x00));
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        ShowActivated = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        MouseEnter += (_, _) => RevealRequested?.Invoke();
    }
}
