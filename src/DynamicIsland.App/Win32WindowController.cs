using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using DynamicIsland.Core;

namespace DynamicIsland.App;

/// <summary>Win32 implementation of the single window-control seam.</summary>
internal sealed class Win32WindowController : IWindowController
{
    public WindowInfo? GetForegroundWindow()
    {
        var handle = NativeMethods.GetForegroundWindow();
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        var title = GetWindowText(handle);
        var className = GetClassNameText(handle);
        var process = GetProcess(handle);
        var exStyle = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GWL_EXSTYLE).ToInt64();

        return new WindowInfo(
            Handle: handle,
            Title: title,
            ClassName: className,
            ProcessName: process.Name,
            ProcessPath: process.Path,
            IsVisible: NativeMethods.IsWindowVisible(handle),
            IsToolWindow: (exStyle & NativeMethods.WS_EX_TOOLWINDOW) != 0);
    }

    public bool Minimize(IntPtr handle) => NativeMethods.ShowWindowAsync(handle, NativeMethods.SW_MINIMIZE);

    public void Restore(IntPtr handle) => NativeMethods.ShowWindowAsync(handle, NativeMethods.SW_RESTORE);

    public void Focus(IntPtr handle) => NativeMethods.SetForegroundWindow(handle);

    public void Close(IntPtr handle) => NativeMethods.PostMessage(handle, NativeMethods.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);

    public bool IsWindowAlive(IntPtr handle) => NativeMethods.IsWindow(handle);

    public string GetWindowTitle(IntPtr handle) => GetWindowText(handle);

    public IntPtr GetWindowIcon(string processPath)
    {
        if (string.IsNullOrWhiteSpace(processPath))
        {
            return IntPtr.Zero;
        }

        var info = new NativeMethods.SHFILEINFO();
        var size = (uint)Marshal.SizeOf<NativeMethods.SHFILEINFO>();
        var result = NativeMethods.SHGetFileInfo(
            processPath,
            0,
            ref info,
            size,
            NativeMethods.SHGFI_ICON | NativeMethods.SHGFI_LARGEICON);
        return result == IntPtr.Zero ? IntPtr.Zero : info.hIcon;
    }

    private static string GetWindowText(IntPtr handle)
    {
        var buffer = new StringBuilder(512);
        NativeMethods.GetWindowText(handle, buffer, buffer.Capacity);
        return buffer.ToString();
    }

    private static string GetClassNameText(IntPtr handle)
    {
        var buffer = new StringBuilder(256);
        NativeMethods.GetClassName(handle, buffer, buffer.Capacity);
        return buffer.ToString();
    }

    private static (string Name, string Path) GetProcess(IntPtr handle)
    {
        NativeMethods.GetWindowThreadProcessId(handle, out var processId);
        try
        {
            using var process = Process.GetProcessById((int)processId);
            return (process.ProcessName, SafeMainModulePath(process));
        }
        catch (Exception)
        {
            return (string.Empty, string.Empty);
        }
    }

    private static string SafeMainModulePath(Process process)
    {
        try
        {
            return process.MainModule?.FileName ?? string.Empty;
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }
}
