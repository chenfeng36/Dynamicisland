namespace DynamicIsland.Core;

/// <summary>Pure geometry rules for capsule placement and the auto-hide reveal zone.</summary>
public static class IslandGeometry
{
    /// <summary>Width of the top-center strip treated as the mouse reveal zone.</summary>
    public const double RevealZoneWidth = 400;

    /// <summary>Depth (from the top edge) of the reveal zone, in pixels.</summary>
    public const double RevealZoneDepth = 4;

    public static Point DefaultPosition(Rect workArea, Size capsuleSize, double topMargin) =>
        new(
            workArea.Left + (workArea.Width - capsuleSize.Width) / 2,
            workArea.Top + topMargin);

    /// <summary>
    /// Resolves the capsule's startup position: the persisted position when one
    /// exists (clamped into the work area), otherwise the default top-center spot.
    /// An explicitly saved (0, 0) is a real position, not a sentinel.
    /// </summary>
    public static Point InitialPosition(AppSettings settings, Rect workArea, Size capsuleSize, double topMargin)
    {
        if (settings.X is null || settings.Y is null)
        {
            return DefaultPosition(workArea, capsuleSize, topMargin);
        }

        var clamped = Clamp(
            new Rect(settings.X.Value, settings.Y.Value, capsuleSize.Width, capsuleSize.Height),
            workArea);
        return new Point(clamped.X, clamped.Y);
    }

    public static Rect Clamp(Rect rect, Rect workArea)
    {
        var x = Math.Clamp(rect.X, workArea.Left, Math.Max(workArea.Left, workArea.Right - rect.Width));
        var y = Math.Clamp(rect.Y, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - rect.Height));
        return rect with { X = x, Y = y };
    }

    public static bool IsInRevealZone(Point point, Rect workArea, double? centerX = null)
    {
        var center = centerX ?? workArea.Left + workArea.Width / 2;
        var horizontalHit = Math.Abs(point.X - center) <= RevealZoneWidth / 2;
        var verticalHit = point.Y >= workArea.Top && point.Y <= workArea.Top + RevealZoneDepth;
        return horizontalHit && verticalHit;
    }
}
