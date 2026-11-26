using FluentAssertions;
using HaxelTimer.Core.Common;

namespace HaxelTimer.Core.UnitTests.Common;

public sealed class ElapsedTimeTests
{
    [Fact]
    public void ToDisplayString_without_days_uses_hh_mm_ss()
    {
        var elapsed = new TimeSpan(hours: 1, minutes: 2, seconds: 3);

        ElapsedTime.ToDisplayString(elapsed).Should().Be("01:02:03");
    }

    [Fact]
    public void ToDisplayString_with_days_uses_d_hh_mm_ss()
    {
        var elapsed = TimeSpan.FromHours(26);

        ElapsedTime.ToDisplayString(elapsed).Should().Be("1.02:00:00");
    }

    [Fact]
    public void ToDisplayString_zero_is_00_00_00()
    {
        ElapsedTime.ToDisplayString(TimeSpan.Zero).Should().Be("00:00:00");
    }
}
