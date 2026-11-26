using FluentAssertions;
using HaxelTimer.Core.Configs;

namespace HaxelTimer.RegressionTests;

/// <summary>
/// Named regression scenarios for preset card summaries (SPEC-V2 §1.4).
/// </summary>
public sealed class PresetSummaryRegressionTests
{
    [Fact]
    public void PresetSummary_Countdown_FormatsDuration()
    {
        var config = new SavedConfig("Foco 25", FeatureType.Countdown, """{"hours":0,"minutes":25,"seconds":0}""");

        PresetSummaryFormatter.Format(config).Should().Be("25:00");

        var withHours = new SavedConfig("Long", FeatureType.Countdown, """{"hours":1,"minutes":5,"seconds":0}""");
        PresetSummaryFormatter.Format(withHours).Should().Be("1:05:00");
    }

    [Fact]
    public void PresetSummary_Alarm_FormatsTimeAndVolume()
    {
        var config = new SavedConfig("Wake", FeatureType.Alarm, """{"time":"07:00","volume":70}""");

        PresetSummaryFormatter.Format(config).Should().Be("07:00 · vol 70");
    }

    [Fact]
    public void PresetSummary_Adhd_CountsAllowedWindows()
    {
        var multi = new SavedConfig("Estudo", FeatureType.Adhd,
            """{"awaySeconds":30,"allowedWindowIds":["Obsidian","msedge","Code"]}""");
        PresetSummaryFormatter.Format(multi).Should().Be("30s · 3 apps");

        var legacy = new SavedConfig("Notepad", FeatureType.Adhd,
            """{"awaySeconds":45,"windowId":"notepad"}""");
        PresetSummaryFormatter.Format(legacy).Should().Be("45s · 1 app");
    }
}
