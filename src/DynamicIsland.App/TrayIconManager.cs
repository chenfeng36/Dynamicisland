using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace DynamicIsland.App;

/// <summary>System-tray icon and menu (show/hide island, auto-hide toggle, exit).</summary>
internal sealed class TrayIconManager : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly Icon _icon;
    private readonly ToolStripMenuItem _autoHideItem;

    public TrayIconManager(bool autoHideEnabled)
    {
        _icon = CreateTrayIcon();
        _notifyIcon = new NotifyIcon
        {
            Icon = _icon,
            Text = "DynamicIsland",
            Visible = true,
        };

        var menu = new ContextMenuStrip();
        var toggleItem = new ToolStripMenuItem("显示/隐藏岛");
        toggleItem.Click += (_, _) => ToggleIslandRequested?.Invoke();

        _autoHideItem = new ToolStripMenuItem("自动隐藏")
        {
            Checked = autoHideEnabled,
            CheckOnClick = true,
        };
        _autoHideItem.CheckedChanged += (_, _) => AutoHideChanged?.Invoke(_autoHideItem.Checked);

        var exitItem = new ToolStripMenuItem("退出");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(toggleItem);
        menu.Items.Add(_autoHideItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);
        _notifyIcon.ContextMenuStrip = menu;
    }

    public event Action? ToggleIslandRequested;

    public event Action<bool>? AutoHideChanged;

    public event Action? ExitRequested;

    /// <summary>Shows a transient warning balloon from the tray icon.</summary>
    public void Notify(string title, string message) =>
        _notifyIcon.ShowBalloonTip(5000, title, message, ToolTipIcon.Warning);

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _icon.Dispose();
    }

    private static Icon CreateTrayIcon()
    {
        using var bitmap = new Bitmap(16, 16);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(Color.FromArgb(255, 16, 17, 21));
            graphics.FillEllipse(brush, 1, 4, 14, 8);
        }

        var handle = bitmap.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            NativeMethods.DestroyIcon(handle);
        }
    }
}
