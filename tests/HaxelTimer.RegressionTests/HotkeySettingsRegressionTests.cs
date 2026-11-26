using FluentAssertions;
using HaxelTimer.Core.Hotkeys;
using HaxelTimer.Infrastructure.Persistence;

namespace HaxelTimer.RegressionTests;

/// <summary>
/// Named regression scenarios for configurable hotkeys (SPEC-V2 §8 / V2-M7 parcial).
/// </summary>
public sealed class HotkeySettingsRegressionTests
{
    [Fact]
    public void HotkeySettings_PersistRoundTrip()
    {
        var dir = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "hotkeys.json");

        try
        {
            var original = new HotkeySettings("F7", "F11");

            {
                var store = new JsonHotkeySettingsStore(path);
                store.Save(original);
            }

            var reloaded = new JsonHotkeySettingsStore(path).Load();
            reloaded.Should().Be(original);
            reloaded.RoutineAdvanceKey.Should().Be("F7");
            reloaded.StopwatchToggleKey.Should().Be("F11");
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void HotkeySettings_CorruptFile_FallsBackToDefaults()
    {
        var dir = Path.Combine(Path.GetTempPath(), "HaxelTimerTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "hotkeys.json");

        try
        {
            File.WriteAllText(path, "<<<broken>>>");

            var loaded = new JsonHotkeySettingsStore(path).Load();
            loaded.Should().Be(HotkeySettings.Defaults);
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
