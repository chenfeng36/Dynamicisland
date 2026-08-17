using System.Drawing;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Core;

namespace DynamicIsland.App;

/// <summary>Extracts per-process icons through the controller seam and caches them as WPF images.</summary>
internal sealed class IconCache
{
    private readonly IWindowController _windows;
    private readonly Dictionary<string, ImageSource> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly ImageSource _fallback = CreateFallbackIcon();

    public IconCache(IWindowController windows) => _windows = windows;

    public ImageSource Get(string processPath)
    {
        if (string.IsNullOrWhiteSpace(processPath))
        {
            return _fallback;
        }

        if (_cache.TryGetValue(processPath, out var cached))
        {
            return cached;
        }

        var icon = _windows.GetWindowIcon(processPath);
        ImageSource source;
        if (icon != IntPtr.Zero)
        {
            source = Imaging.CreateBitmapSourceFromHIcon(
                icon,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            NativeMethods.DestroyIcon(icon);
        }
        else
        {
            source = _fallback;
        }

        _cache[processPath] = source;
        return source;
    }

    private static ImageSource CreateFallbackIcon()
    {
        using var bitmap = SystemIcons.Application.ToBitmap();
        var hBitmap = bitmap.GetHbitmap();
        try
        {
            var source = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        finally
        {
            NativeMethods.DeleteObject(hBitmap);
        }
    }
}

