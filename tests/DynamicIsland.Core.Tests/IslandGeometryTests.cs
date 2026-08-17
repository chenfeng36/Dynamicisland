using DynamicIsland.Core;

namespace DynamicIsland.Core.Tests;

public class IslandGeometryTests
{
    private static readonly Rect WorkArea = new(0, 0, 1440, 852);

    [Fact]
    public void Default_position_centers_capsule_at_top_of_work_area()
    {
        var position = IslandGeometry.DefaultPosition(WorkArea, capsuleSize: new Size(300, 36), topMargin: 8);

        Assert.Equal(570, position.X);
        Assert.Equal(8, position.Y);
    }

    [Fact]
    public void Clamp_keeps_capsule_fully_inside_work_area()
    {
        var clamped = IslandGeometry.Clamp(
            new Rect(2000, -50, 300, 36),
            WorkArea);

        Assert.Equal(WorkArea.Right - 300, clamped.X);
        Assert.Equal(WorkArea.Top, clamped.Y);
    }

    [Fact]
    public void Clamp_leaves_in_bounds_position_untouched()
    {
        var original = new Rect(400, 120, 300, 36);

        Assert.Equal(original, IslandGeometry.Clamp(original, WorkArea));
    }

    [Fact]
    public void Top_center_reveal_zone_contains_top_edge_point_near_center()
    {
        Assert.True(IslandGeometry.IsInRevealZone(new Point(720, 2), WorkArea));
    }

    [Fact]
    public void Reveal_zone_rejects_point_far_from_top_center()
    {
        Assert.False(IslandGeometry.IsInRevealZone(new Point(100, 400), WorkArea));
        Assert.False(IslandGeometry.IsInRevealZone(new Point(20, 2), WorkArea));
    }

    [Fact]
    public void Reveal_zone_centers_on_a_custom_island_position()
    {
        Assert.True(IslandGeometry.IsInRevealZone(new Point(400, 2), WorkArea, centerX: 400));
        Assert.False(IslandGeometry.IsInRevealZone(new Point(720, 2), WorkArea, centerX: 400));
    }

    [Fact]
    public void Initial_position_defaults_to_center_when_unpositioned()
    {
        var position = IslandGeometry.InitialPosition(
            new AppSettings(),
            WorkArea,
            capsuleSize: new Size(300, 36),
            topMargin: 8);

        Assert.Equal(570, position.X);
        Assert.Equal(8, position.Y);
    }

    [Fact]
    public void Initial_position_clamps_saved_position_into_work_area()
    {
        var position = IslandGeometry.InitialPosition(
            new AppSettings { X = 2000, Y = -50 },
            WorkArea,
            capsuleSize: new Size(300, 36),
            topMargin: 8);

        Assert.Equal(WorkArea.Right - 300, position.X);
        Assert.Equal(WorkArea.Top, position.Y);
    }

    [Fact]
    public void Initial_position_preserves_explicit_origin()
    {
        var position = IslandGeometry.InitialPosition(
            new AppSettings { X = 0, Y = 0 },
            WorkArea,
            capsuleSize: new Size(300, 36),
            topMargin: 8);

        Assert.Equal(0, position.X);
        Assert.Equal(0, position.Y);
    }
}
