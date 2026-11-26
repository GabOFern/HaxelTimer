using FluentAssertions;
using HaxelTimer.Core.Time;

namespace HaxelTimer.RegressionTests;

/// <summary>
/// Named regression scenarios for wall clock display (SPEC-V2 §3 / V2-M3).
/// </summary>
public sealed class WallClockRegressionTests
{
    [Fact]
    public void WallClock_FormatsLocalTime_HHmmss()
    {
        var local = new DateTimeOffset(2026, 11, 26, 14, 30, 0, TimeSpan.FromHours(-3));

        WallClockFormatter.Format(local).Should().Be("14:30:00");
        WallClockFormatter.FormatDate(local).Should().Be("26/11/2026");

        var oneSecondLater = local.AddSeconds(1);
        WallClockFormatter.Format(oneSecondLater).Should().Be("14:30:01");
    }
}
