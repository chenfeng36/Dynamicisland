using DynamicIsland.Core;

namespace DynamicIsland.Core.Tests;

public class SettingsStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"di-tests-{Guid.NewGuid():N}");

    public SettingsStoreTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    private string SettingsPath() => Path.Combine(_dir, "settings.json");

    [Fact]
    public void Round_trip_preserves_values()
    {
        var store = new SettingsStore();
        var settings = new AppSettings { X = 640, Y = 12, AutoHideEnabled = false };

        store.Save(SettingsPath(), settings);
        var loaded = store.Load(SettingsPath());

        Assert.Equal(settings, loaded);
    }

    [Fact]
    public void Missing_file_yields_defaults()
    {
        var loaded = new SettingsStore().Load(SettingsPath());

        Assert.Equal(AppSettings.Default, loaded);
    }

    [Fact]
    public void Corrupt_file_yields_defaults()
    {
        File.WriteAllText(SettingsPath(), "{ not valid json");

        var loaded = new SettingsStore().Load(SettingsPath());

        Assert.Equal(AppSettings.Default, loaded);
    }

    [Fact]
    public void Default_settings_have_auto_hide_enabled()
    {
        Assert.True(AppSettings.Default.AutoHideEnabled);
    }

    [Fact]
    public void Explicit_zero_position_survives_round_trip()
    {
        var store = new SettingsStore();
        var settings = new AppSettings { X = 0, Y = 0, AutoHideEnabled = true };

        store.Save(SettingsPath(), settings);
        var loaded = new SettingsStore().Load(SettingsPath());

        Assert.Equal(settings, loaded);
    }

    [Fact]
    public void Default_settings_have_no_position()
    {
        Assert.Null(AppSettings.Default.X);
        Assert.Null(AppSettings.Default.Y);
    }
}
