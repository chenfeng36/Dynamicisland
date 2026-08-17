using System.IO;
using System.Windows;
using System.Windows.Interop;
using DynamicIsland.Core;
using Application = System.Windows.Application;

namespace DynamicIsland.App;

public partial class App : Application
{
    private MainWindow? _window;
    private TrayIconManager? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var settingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DynamicIsland",
            "settings.json");
        var settings = new SettingsStore().Load(settingsPath);

        var controller = new Win32WindowController();
        var icons = new IconCache(controller);

        _tray = new TrayIconManager(settings.AutoHideEnabled);
        var window = new MainWindow(icons, new SettingsStore(), settingsPath, settings);
        _window = window;
        _tray.ToggleIslandRequested += () => window.ToggleIslandVisibility();
        _tray.AutoHideChanged += enabled => window.SetAutoHideEnabled(enabled);
        _tray.ExitRequested += RequestExit;

        window.Show();
        var selfHandle = new WindowInteropHelper(window).Handle;
        if (!window.Attach(new IslandSession(controller, selfHandle)))
        {
            _tray.Notify(
                "DynamicIsland — 热键注册失败",
                "Ctrl+Alt+D 可能已被其他程序占用，收纳快捷键不可用。");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        if (_window is not null)
        {
            _window.AllowClose = true;
            _window.Close();
        }

        base.OnExit(e);
    }

    private void RequestExit()
    {
        if (_window is not null)
        {
            _window.AllowClose = true;
        }

        Shutdown();
    }
}
