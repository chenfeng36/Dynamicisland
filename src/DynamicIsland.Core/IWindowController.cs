namespace DynamicIsland.Core;

/// <summary>
/// The single seam where all Win32 window operations converge. UI and session
/// logic depend only on this interface so tests can inject a fake.
/// </summary>
public interface IWindowController
{
    WindowInfo? GetForegroundWindow();

    /// <summary>Minimizes the window. Returns false when the call failed.</summary>
    bool Minimize(IntPtr handle);

    void Restore(IntPtr handle);

    void Focus(IntPtr handle);

    void Close(IntPtr handle);

    bool IsWindowAlive(IntPtr handle);

    string GetWindowTitle(IntPtr handle);

    /// <summary>Extracts the small application icon for an executable path.</summary>
    IntPtr GetWindowIcon(string processPath);
}
