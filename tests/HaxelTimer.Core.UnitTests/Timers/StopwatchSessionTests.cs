using FluentAssertions;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;

namespace HaxelTimer.Core.UnitTests.Timers;

public sealed class StopwatchSessionTests
{
    private static FakeClock CreateClock() =>
        new(new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Start_then_advance_90s_yields_1m30s_Running()
    {
        var clock = CreateClock();
        var session = new StopwatchSession(clock);

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(90));

        session.State.Should().Be(SessionState.Running);
        session.Elapsed.Should().Be(TimeSpan.FromSeconds(90));
        ElapsedTime.ToDisplayString(session.Elapsed).Should().Be("00:01:30");
    }

    [Fact]
    public void Pause_freezes_elapsed_while_time_advances()
    {
        var clock = CreateClock();
        var session = new StopwatchSession(clock);

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(60));
        session.Pause();
        clock.Advance(TimeSpan.FromSeconds(30));

        session.State.Should().Be(SessionState.Paused);
        session.Elapsed.Should().Be(TimeSpan.FromSeconds(60));
    }

    [Fact]
    public void Resume_continues_from_paused_elapsed()
    {
        var clock = CreateClock();
        var session = new StopwatchSession(clock);

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(60));
        session.Pause();
        clock.Advance(TimeSpan.FromSeconds(30));
        session.Resume();
        clock.Advance(TimeSpan.FromSeconds(15));

        session.State.Should().Be(SessionState.Running);
        session.Elapsed.Should().Be(TimeSpan.FromSeconds(75));
    }

    [Fact]
    public void Reset_clears_elapsed_and_returns_to_Idle()
    {
        var clock = CreateClock();
        var session = new StopwatchSession(clock);

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(45));
        session.Reset();

        session.State.Should().Be(SessionState.Idle);
        session.Elapsed.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Running_past_one_day_includes_days_in_display()
    {
        var clock = CreateClock();
        var session = new StopwatchSession(clock);

        session.Start();
        clock.Advance(TimeSpan.FromHours(26));

        session.Elapsed.Should().Be(TimeSpan.FromHours(26));
        ElapsedTime.ToDisplayString(session.Elapsed).Should().Be("1.02:00:00");
    }
}
