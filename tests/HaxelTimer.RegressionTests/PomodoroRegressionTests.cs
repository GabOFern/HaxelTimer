using FluentAssertions;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;

namespace HaxelTimer.RegressionTests;

public sealed class PomodoroRegressionTests
{
    [Fact]
    public void Pomodoro_AutoAdvance_TransitionsFocusToBreak()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var config = new PomodoroConfig(
            focusMinutes: 1,
            breakMinutes: 5,
            autoAdvance: true);
        var session = new PomodoroSession(clock, config);

        session.Start();
        session.CurrentPhase.Should().Be(PomodoroPhase.Focus);
        session.Remaining.Should().Be(TimeSpan.FromMinutes(1));
        session.State.Should().Be(SessionState.Running);

        clock.Advance(TimeSpan.FromMinutes(1));
        session.Tick();

        session.CurrentPhase.Should().Be(PomodoroPhase.Break);
        session.Remaining.Should().Be(TimeSpan.FromMinutes(5));
        session.State.Should().Be(SessionState.Running);
        session.FocusCountCompleted.Should().Be(1);
    }

    [Fact]
    public void Pomodoro_ManualAdvance_WaitsForConfirm()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var config = new PomodoroConfig(
            focusMinutes: 1,
            breakMinutes: 5,
            autoAdvance: false);
        var session = new PomodoroSession(clock, config);

        session.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        session.Tick();

        session.State.Should().Be(SessionState.WaitingNextPhase);
        session.CurrentPhase.Should().Be(PomodoroPhase.Focus);

        session.ConfirmNextPhase();

        session.State.Should().Be(SessionState.Running);
        session.CurrentPhase.Should().Be(PomodoroPhase.Break);
        session.Remaining.Should().Be(TimeSpan.FromMinutes(5));
    }
}
