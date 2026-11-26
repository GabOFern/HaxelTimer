using FluentAssertions;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;

namespace HaxelTimer.RegressionTests;

public sealed class ElapsedTimeRegressionTests
{
    [Fact]
    public void ElapsedTime_OverOneDay_IncludesDayComponent()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var session = new StopwatchSession(clock);

        session.Start();
        clock.Advance(TimeSpan.FromHours(26));

        session.Elapsed.Should().Be(TimeSpan.FromHours(26));
        ElapsedTime.ToDisplayString(session.Elapsed).Should().Be("1.02:00:00");
    }
}
