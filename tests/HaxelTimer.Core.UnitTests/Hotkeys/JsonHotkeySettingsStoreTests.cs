using FluentAssertions;
using HaxelTimer.Core.Hotkeys;
using HaxelTimer.Infrastructure.Persistence;

namespace HaxelTimer.Core.UnitTests.Hotkeys;

public sealed class JsonHotkeySettingsStoreTests
{
    [Fact]
    public void DefaultFilePath_points_to_LocalAppData_HaxelTimer_hotkeys()
    {
        var expected = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HaxelTimer",
            "hotkeys.json");

        JsonHotkeySettingsStore.DefaultFilePath.Should().Be(expected);
    }

    [Fact]
    public void Defaults_are_F8_and_F9()
    {
        HotkeySettings.Defaults.RoutineAdvanceKey.Should().Be("F8");
        HotkeySettings.Defaults.StopwatchToggleKey.Should().Be("F9");
    }

    [Fact]
    public void Missing_file_returns_defaults_without_throwing()
    {
        var path = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"), "missing-hotkeys.json");

        var act = () => new JsonHotkeySettingsStore(path).Load();
        act.Should().NotThrow();

        var loaded = new JsonHotkeySettingsStore(path).Load();
        loaded.Should().Be(HotkeySettings.Defaults);
    }

    [Fact]
    public void Corrupt_file_returns_defaults_without_throwing()
    {
        var dir = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "hotkeys.json");

        try
        {
            File.WriteAllText(path, "{ not valid json !!!");

            HotkeySettings? loaded = null;
            var act = () => loaded = new JsonHotkeySettingsStore(path).Load();
            act.Should().NotThrow();

            loaded.Should().Be(HotkeySettings.Defaults);
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Save_then_Load_round_trips_custom_keys()
    {
        var dir = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "hotkeys.json");

        try
        {
            var store = new JsonHotkeySettingsStore(path);
            var settings = new HotkeySettings("F7", "F10");
            store.Save(settings);

            File.Exists(path).Should().BeTrue();

            var reloaded = new JsonHotkeySettingsStore(path).Load();
            reloaded.RoutineAdvanceKey.Should().Be("F7");
            reloaded.StopwatchToggleKey.Should().Be("F10");
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Blank_keys_in_file_fall_back_to_defaults()
    {
        var dir = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "hotkeys.json");

        try
        {
            File.WriteAllText(path, """{"version":1,"routineAdvanceKey":"  ","stopwatchToggleKey":null}""");

            var loaded = new JsonHotkeySettingsStore(path).Load();
            loaded.RoutineAdvanceKey.Should().Be("F8");
            loaded.StopwatchToggleKey.Should().Be("F9");
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
