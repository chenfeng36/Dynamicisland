using System.Runtime.InteropServices;

namespace DynamicIsland.App;

/// <summary>
/// Best-effort DWM acrylic blur behind a layered window. When the undocumented
/// API fails, the window keeps its translucent fill, so there is always a
/// graceful fallback.
/// </summary>
internal static class AcrylicGlass
{
    /// <summary>Dark tint in AABBGGRR format (~63% opaque, base color #101115).</summary>
    private const int DarkTint = unchecked((int)0xA0151110);

    public static bool Apply(IntPtr hwnd)
    {
        var accent = new NativeMethods.AccentPolicy
        {
            AccentState = NativeMethods.AccentState.AcrylicBlurBehind,
            AccentFlags = 2,
            GradientColor = DarkTint,
        };

        var accentSize = Marshal.SizeOf<NativeMethods.AccentPolicy>();
        var accentPtr = Marshal.AllocHGlobal(accentSize);
        try
        {
            Marshal.StructureToPtr(accent, accentPtr, fDeleteOld: false);
            var data = new NativeMethods.WindowCompositionAttributeData
            {
                Attribute = NativeMethods.WindowCompositionAttribute.WCA_ACCENT_POLICY,
                Data = accentPtr,
                SizeOfData = accentSize,
            };
            return NativeMethods.SetWindowCompositionAttribute(hwnd, ref data) != 0;
        }
        finally
        {
            Marshal.FreeHGlobal(accentPtr);
        }
    }

}
