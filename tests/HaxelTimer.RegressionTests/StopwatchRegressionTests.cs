using FluentAssertions;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;

namespace HaxelTimer.RegressionTests;

public sealed class StopwatchRegressionTests
{
    [Fact]
    public void Stopwatch_StartPauseResume_ElapsedIsCorrect()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var session = new StopwatchSession(clock);

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(90));
        session.Elapsed.Should().Be(TimeSpan.FromSeconds(90));
        session.State.Should().Be(SessionState.Running);

        session.Pause();
        clock.Advance(TimeSpan.FromSeconds(30));
        session.Elapsed.Should().Be(TimeSpan.FromSeconds(90));
        session.State.Should().Be(SessionState.Paused);

        session.Resume();
        clock.Advance(TimeSpan.FromSeconds(15));
        session.Elapsed.Should().Be(TimeSpan.FromSeconds(105));
        session.State.Should().Be(SessionState.Running);
    }
}
