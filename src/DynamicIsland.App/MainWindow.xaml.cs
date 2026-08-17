using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DynamicIsland.Core;
using CoreRect = DynamicIsland.Core.Rect;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Point = System.Windows.Point;
using Size = DynamicIsland.Core.Size;

namespace DynamicIsland.App;

public partial class MainWindow : Window
{
    private const double CollapsedWidth = 300;
    private const double CollapsedHeight = 38;
    private const double ExpandedWidth = 360;
    private const double DragThreshold = 4;
    private const int HotkeyId = 0xD1;
    private const int MaxCollapsedIcons = 6;

    private readonly IconCache _icons;
    private readonly SettingsStore _store;
    private readonly string _settingsPath;
    private readonly DispatcherTimer _refreshTimer;
    private readonly DispatcherTimer _fadeTimer;
    private RevealStripWindow? _revealStrip;
    private AppSettings _settings;
    private IslandSession? _session;
    private HwndSource? _source;

    private bool _expanded;
    private bool _dragging;
    private bool _fadingOut;
    private bool _manuallyHidden;
    private bool _autoHideEnabled;
    private Point _pressPoint;
    private double _pressLeft;
    private double _pressTop;
    private string _lastListFingerprint = string.Empty;

    internal MainWindow(IconCache icons, SettingsStore store, string settingsPath, AppSettings settings)
    {
        InitializeComponent();
        _icons = icons;
        _store = store;
        _settingsPath = settingsPath;
        _settings = settings;
        _autoHideEnabled = settings.AutoHideEnabled;

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _refreshTimer.Tick += (_, _) =>
        {
            _session?.Refresh();
            UpdateUi();
        };

        _fadeTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        _fadeTimer.Tick += (_, _) =>
        {
            _fadeTimer.Stop();
            FadeOut();
        };

        MouseEnter += (_, _) => CancelFade();
        MouseLeave += (_, _) =>
        {
            if (_session is null || _session.Entries.Count == 0)
            {
                ScheduleFade();
            }
        };
    }

    /// <summary>Allows the tray to force the window closed when the app exits.</summary>
    public bool AllowClose { get; set; }

    public event Action? AutoHideSettingsChanged;

    public void Attach(IslandSession session)
    {
        _session = session;
        _source = (HwndSource)PresentationSource.FromVisual(this)!;
        _source.AddHook(WndProc);
        NativeMethods.RegisterHotKey(
            _source.Handle,
            HotkeyId,
            NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT,
            NativeMethods.VK_D);
        _refreshTimer.Start();
        UpdateUi();
    }

    public void ToggleIslandVisibility()
    {
        if (IsVisible && !_fadingOut)
        {
            _manuallyHidden = true;
            CancelFade();
            FadeOut();
        }
        else
        {
            _manuallyHidden = false;
            Reveal();
        }
    }

    public void SetAutoHideEnabled(bool enabled)
    {
        _autoHideEnabled = enabled;
        _settings = _settings with { AutoHideEnabled = enabled };
        SaveSettings();

        if (enabled)
        {
            UpdateUi();
        }
        else if (!IsVisible && !_manuallyHidden)
        {
            Reveal();
        }

        AutoHideSettingsChanged?.Invoke();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowClose)
        {
            e.Cancel = true;
        }

        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        _refreshTimer.Stop();
        _fadeTimer.Stop();
        if (_source is not null)
        {
            NativeMethods.UnregisterHotKey(_source.Handle, HotkeyId);
            _source.RemoveHook(WndProc);
        }

        _revealStrip?.Close();
        base.OnClosed(e);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var workArea = WorkArea();
        if (_settings.X == 0 && _settings.Y == 0)
        {
            var position = IslandGeometry.DefaultPosition(
                workArea,
                new Size(Width, Height),
                topMargin: 8);
            Left = position.X;
            Top = position.Y;
        }
        else
        {
            var clamped = IslandGeometry.Clamp(
                new CoreRect(_settings.X, _settings.Y, Width, Height),
                workArea);
            Left = clamped.X;
            Top = clamped.Y;
        }

        UpdateUi();
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (_expanded)
        {
            Collapse();
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            OnHotkeyPressed();
        }

        return IntPtr.Zero;
    }

    private void OnHotkeyPressed()
    {
        if (_session is null)
        {
            return;
        }

        if (_session.StashForeground())
        {
            _manuallyHidden = false;
        }

        UpdateUi();
    }

    private void UpdateUi()
    {
        if (_session is null)
        {
            return;
        }

        var entries = _session.Entries.Snapshot;
        var fingerprint = string.Join("|", entries.Select(entry => $"{entry.Handle}:{entry.Title}"));
        if (fingerprint != _lastListFingerprint)
        {
            _lastListFingerprint = fingerprint;
            var viewModels = entries
                .Select(entry => new StashItemViewModel
                {
                    Handle = entry.Handle,
                    Title = entry.Title,
                    Icon = _icons.Get(entry.ProcessPath),
                })
                .ToList();

            CollapsedIcons.ItemsSource = viewModels.Take(MaxCollapsedIcons).ToList();
            ExpandedList.ItemsSource = viewModels;
        }

        OverflowText.Text = entries.Count > MaxCollapsedIcons ? $"+{entries.Count - MaxCollapsedIcons}" : string.Empty;
        OverflowText.Visibility = entries.Count > MaxCollapsedIcons ? Visibility.Visible : Visibility.Collapsed;
        EmptyDot.Visibility = entries.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        HeaderText.Text = entries.Count == 0 ? "暂无收纳的窗口" : $"已收纳 {entries.Count} 个窗口";
        RestoreAllButton.IsEnabled = entries.Count > 0;

        if (entries.Count == 0)
        {
            if (_expanded)
            {
                Collapse();
            }

            ScheduleFade();
        }
        else
        {
            CancelFade();
            if (!IsVisible && !_manuallyHidden)
            {
                Reveal();
            }
        }
    }

    private void Expand()
    {
        if (_expanded)
        {
            return;
        }

        _expanded = true;
        CancelFade();
        ExpandedPanel.Visibility = Visibility.Visible;
        CollapsedPanel.Visibility = Visibility.Collapsed;
        AnimateSize(ExpandedWidth, ComputeExpandedHeight());
    }

    private void Collapse()
    {
        if (!_expanded)
        {
            return;
        }

        _expanded = false;
        AnimateSize(
            CollapsedWidth,
            CollapsedHeight,
            onCompleted: () =>
            {
                ExpandedPanel.Visibility = Visibility.Collapsed;
                CollapsedPanel.Visibility = Visibility.Visible;
                UpdateUi();
            });
    }

    private void ToggleExpand()
    {
        if (!IsVisible || _fadingOut)
        {
            return;
        }

        if (_expanded)
        {
            Collapse();
        }
        else
        {
            Expand();
        }
    }

    private double ComputeExpandedHeight()
    {
        var count = _session?.Entries.Count ?? 0;
        var visibleRows = Math.Clamp(Math.Max(count, 1), 1, 6);
        return Math.Clamp(36 + (visibleRows * 36) + 52, 120, 320);
    }

    private void AnimateSize(double width, double height, Action? onCompleted = null)
    {
        var duration = TimeSpan.FromMilliseconds(260);
        var easing = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 };

        BeginAnimation(WidthProperty, null);
        BeginAnimation(HeightProperty, null);

        var fromWidth = Width;
        var fromHeight = Height;

        var widthAnimation = new DoubleAnimation(fromWidth, width, duration)
        {
            EasingFunction = easing,
            FillBehavior = FillBehavior.Stop,
        };
        widthAnimation.Completed += (_, _) => Width = width;

        var heightAnimation = new DoubleAnimation(fromHeight, height, duration)
        {
            EasingFunction = easing,
            FillBehavior = FillBehavior.Stop,
        };
        heightAnimation.Completed += (_, _) =>
        {
            Height = height;
            onCompleted?.Invoke();
        };

        BeginAnimation(WidthProperty, widthAnimation);
        BeginAnimation(HeightProperty, heightAnimation);
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _pressPoint = e.GetPosition(this);
        _pressLeft = Left;
        _pressTop = Top;
        _dragging = false;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var point = e.GetPosition(this);
        var dx = point.X - _pressPoint.X;
        var dy = point.Y - _pressPoint.Y;
        if (!_dragging && (Math.Abs(dx) > DragThreshold || Math.Abs(dy) > DragThreshold))
        {
            _dragging = true;
            Capsule.CaptureMouse();
        }

        if (!_dragging)
        {
            return;
        }

        var clamped = IslandGeometry.Clamp(
            new CoreRect(_pressLeft + dx, _pressTop + dy, ActualWidth, ActualHeight),
            WorkArea());
        Left = clamped.X;
        Top = clamped.Y;
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragging)
        {
            Capsule.ReleaseMouseCapture();
            _dragging = false;
            SavePosition();
            return;
        }

        ToggleExpand();
    }

    private void OnItemMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (sender is FrameworkElement { DataContext: StashItemViewModel item })
        {
            Restore(item.Handle);
        }
    }

    private void OnRestoreMenuItemClick(object sender, RoutedEventArgs e) =>
        Restore(HandleOf(sender));

    private void OnUnstashMenuItemClick(object sender, RoutedEventArgs e)
    {
        var handle = HandleOf(sender);
        if (handle != IntPtr.Zero)
        {
            _session?.Unstash(handle);
            UpdateUi();
        }
    }

    private void OnCloseMenuItemClick(object sender, RoutedEventArgs e)
    {
        var handle = HandleOf(sender);
        if (handle == IntPtr.Zero || _session is null)
        {
            return;
        }

        var entry = _session.Entries.Find(handle);
        if (entry is null)
        {
            return;
        }

        var result = System.Windows.MessageBox.Show(
            this,
            $"确定要关闭「{entry.Title}」吗？未保存的内容可能会丢失。",
            "DynamicIsland",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (result == MessageBoxResult.Yes)
        {
            _session.Close(handle);
            UpdateUi();
        }
    }

    private void OnRestoreAllClick(object sender, RoutedEventArgs e)
    {
        _session?.RestoreAll();
        UpdateUi();
        Collapse();
    }

    private static IntPtr HandleOf(object sender)
    {
        if (sender is FrameworkElement { DataContext: StashItemViewModel item })
        {
            return item.Handle;
        }

        return IntPtr.Zero;
    }

    private void Restore(IntPtr handle)
    {
        if (handle != IntPtr.Zero && _session?.Restore(handle) == true)
        {
            UpdateUi();
        }
    }

    private void SavePosition()
    {
        _settings = _settings with { X = Left, Y = Top };
        SaveSettings();
    }

    private void SaveSettings()
    {
        try
        {
            _store.Save(_settingsPath, _settings);
        }
        catch (IOException)
        {
            // Position/auto-hide persistence is best-effort; the app keeps working.
        }
    }

    private void ScheduleFade()
    {
        if (_fadingOut || !IsVisible || !_autoHideEnabled || _manuallyHidden || _expanded)
        {
            return;
        }

        if (IsCursorInRevealZone())
        {
            return;
        }

        _fadeTimer.Start();
    }

    private void CancelFade()
    {
        _fadeTimer.Stop();
    }

    private void FadeOut()
    {
        if (_fadingOut || !IsVisible)
        {
            return;
        }

        _fadingOut = true;
        var animation = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(160))
        {
            FillBehavior = FillBehavior.Stop,
        };
        animation.Completed += (_, _) =>
        {
            Opacity = 1;
            _fadingOut = false;
            if (IsCursorInRevealZone())
            {
                // The mouse is still parked at the top edge; keep the island visible
                // instead of hiding it and immediately re-revealing it.
                Show();
            }
            else
            {
                Hide();
                ShowRevealStripIfNeeded();
            }
        };
        BeginAnimation(OpacityProperty, animation);
    }

    private void Reveal()
    {
        _fadingOut = false;
        CancelFade();
        HideRevealStrip();
        if (!IsVisible)
        {
            Show();
        }

        Opacity = 0;
        BeginAnimation(
            OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));

        if (_session is { Entries.Count: 0 })
        {
            ScheduleFade();
        }
    }

    private void ShowRevealStripIfNeeded()
    {
        if (!_autoHideEnabled || _manuallyHidden || _session is null || _session.Entries.Count > 0)
        {
            return;
        }

        _revealStrip ??= CreateRevealStrip();
        _revealStrip.Left = Left + (ActualWidth / 2) - (_revealStrip.Width / 2);
        _revealStrip.Top = WorkArea().Top;
        _revealStrip.Show();
    }

    private RevealStripWindow CreateRevealStrip()
    {
        var strip = new RevealStripWindow();
        strip.RevealRequested += Reveal;
        return strip;
    }

    private void HideRevealStrip()
    {
        _revealStrip?.Hide();
    }

    private bool IsCursorInRevealZone()
    {
        if (!NativeMethods.GetCursorPos(out var cursor))
        {
            return false;
        }

        var dpi = VisualTreeHelper.GetDpi(this);
        return IslandGeometry.IsInRevealZone(
            new DynamicIsland.Core.Point(cursor.X / dpi.DpiScaleX, cursor.Y / dpi.DpiScaleY),
            WorkArea(),
            centerX: Left + (ActualWidth / 2));
    }

    private static CoreRect WorkArea()
    {
        var area = SystemParameters.WorkArea;
        return new CoreRect(area.X, area.Y, area.Width, area.Height);
    }
}
