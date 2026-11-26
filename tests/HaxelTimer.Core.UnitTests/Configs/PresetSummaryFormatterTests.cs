using FluentAssertions;
using HaxelTimer.Core.Configs;

namespace HaxelTimer.Core.UnitTests.Configs;

public sealed class PresetSummaryFormatterTests
{
    [Theory]
    [InlineData("""{"hours":0,"minutes":25,"seconds":0}""", "25:00")]
    [InlineData("""{"hours":0,"minutes":1,"seconds":5}""", "01:05")]
    [InlineData("""{"hours":1,"minutes":5,"seconds":0}""", "1:05:00")]
    [InlineData("""{"Hours":0,"Minutes":10,"Seconds":30}""", "10:30")]
    public void Format_Countdown_FormatsDuration(string optionsJson, string expected)
    {
        var config = new SavedConfig("Sprint", FeatureType.Countdown, optionsJson);

        PresetSummaryFormatter.Format(config).Should().Be(expected);
    }

    [Fact]
    public void Format_Alarm_FormatsTimeAndVolume()
    {
        var config = new SavedConfig("Wake", FeatureType.Alarm, """{"time":"07:00","volume":70}""");

        PresetSummaryFormatter.Format(config).Should().Be("07:00 · vol 70");
    }

    [Fact]
    public void Format_Pomodoro_FormatsFocusAndBreak()
    {
        var config = new SavedConfig("Deep", FeatureType.Pomodoro,
            """{"focusMinutes":25,"breakMinutes":5,"autoAdvance":true}""");

        PresetSummaryFormatter.Format(config).Should().Be("25m foco / 5m pausa");
    }

    [Fact]
    public void Format_Pomodoro_IncludesLongBreakWhenPresent()
    {
        var config = new SavedConfig("Deep+", FeatureType.Pomodoro,
            """{"focusMinutes":25,"breakMinutes":5,"longBreakMinutes":15}""");

        PresetSummaryFormatter.Format(config).Should().Be("25m foco / 5m pausa / 15m longa");
    }

    [Fact]
    public void Format_Routine_FormatsStepCountAndTotalMinutes()
    {
        var config = new SavedConfig("Treino", FeatureType.Routine,
            """{"name":"Treino","steps":[{"name":"Agachar","minutes":2,"seconds":0},{"name":"Descanso","minutes":1,"seconds":0}]}""");

        PresetSummaryFormatter.Format(config).Should().Be("2 passos · total 3m");
    }

    [Fact]
    public void Format_Routine_CountsStepsAfterRepeatExpansion()
    {
        var config = new SavedConfig("Treino×3", FeatureType.Routine,
            """{"name":"Treino","steps":[{"name":"Work","minutes":2,"seconds":0,"repeat":3}]}""");

        PresetSummaryFormatter.Format(config).Should().Be("3 passos · total 6m");
    }

    [Fact]
    public void Format_Adhd_CountsAllowedWindows()
    {
        var config = new SavedConfig("Estudo", FeatureType.Adhd,
            """{"awaySeconds":30,"allowedWindowIds":["Obsidian","msedge","Code"]}""");

        PresetSummaryFormatter.Format(config).Should().Be("30s · 3 apps");
    }

    [Fact]
    public void Format_Adhd_LegacyWindowId_CountsAsOneApp()
    {
        var config = new SavedConfig("Notepad", FeatureType.Adhd,
            """{"awaySeconds":30,"windowId":"process:title"}""");

        PresetSummaryFormatter.Format(config).Should().Be("30s · 1 app");
    }

    [Theory]
    [InlineData(FeatureType.Countdown, "not-json")]
    [InlineData(FeatureType.Alarm, "{")]
    [InlineData(FeatureType.Pomodoro, "")]
    [InlineData(FeatureType.Routine, "null")]
    [InlineData(FeatureType.Adhd, """{"awaySeconds":30}""")]
    [InlineData(FeatureType.Stopwatch, "{}")]
    public void Format_InvalidOrUnsupported_ReturnsEmDash(FeatureType type, string optionsJson)
    {
        var config = new SavedConfig("X", type, optionsJson);

        PresetSummaryFormatter.Format(config).Should().Be("—");
    }

    [Fact]
    public void Format_NullConfig_Throws()
    {
        var act = () => PresetSummaryFormatter.Format(null!);

        act.Should().Throw<ArgumentNullException>();
    }
}
