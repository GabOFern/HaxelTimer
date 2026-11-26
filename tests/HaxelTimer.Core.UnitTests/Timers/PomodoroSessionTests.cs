using FluentAssertions;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;

namespace HaxelTimer.Core.UnitTests.Timers;

public sealed class PomodoroSessionTests
{
    private static FakeClock CreateClock() =>
        new(new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Start_begins_Focus_with_configured_duration()
    {
        var clock = CreateClock();
        var config = new PomodoroConfig(focusMinutes: 25, breakMinutes: 5, autoAdvance: true);
        var session = new PomodoroSession(clock, config);

        session.Start();

        session.State.Should().Be(SessionState.Running);
        session.CurrentPhase.Should().Be(PomodoroPhase.Focus);
        session.Remaining.Should().Be(TimeSpan.FromMinutes(25));
    }

    [Fact]
    public void AutoAdvance_moves_from_Focus_to_Break()
    {
        var clock = CreateClock();
        var config = new PomodoroConfig(focusMinutes: 1, breakMinutes: 5, autoAdvance: true);
        var session = new PomodoroSession(clock, config);

        session.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        session.Tick();

        session.State.Should().Be(SessionState.Running);
        session.CurrentPhase.Should().Be(PomodoroPhase.Break);
        session.Remaining.Should().Be(TimeSpan.FromMinutes(5));
        session.FocusCountCompleted.Should().Be(1);
    }

    [Fact]
    public void AutoAdvance_false_enters_WaitingNextPhase_until_confirmed()
    {
        var clock = CreateClock();
        var config = new PomodoroConfig(focusMinutes: 1, breakMinutes: 5, autoAdvance: false);
        var session = new PomodoroSession(clock, config);

        session.Start();
        clock.Advance(TimeSpan.FromMinutes(1));
        session.Tick();

        session.State.Should().Be(SessionState.WaitingNextPhase);
        session.CurrentPhase.Should().Be(PomodoroPhase.Focus);
        session.FocusCountCompleted.Should().Be(1);

        session.ConfirmNextPhase();

        session.State.Should().Be(SessionState.Running);
        session.CurrentPhase.Should().Be(PomodoroPhase.Break);
        session.Remaining.Should().Be(TimeSpan.FromMinutes(5));
    }

    [Fact]
    public void Long_break_occurs_every_N_focus_completions()
    {
        var clock = CreateClock();
        var config = new PomodoroConfig(
            focusMinutes: 1,
            breakMinutes: 1,
            longBreakMinutes: 3,
            longBreakEvery: 2,
            autoAdvance: true);
        var session = new PomodoroSession(clock, config);

        session.Start();

        // Complete first focus → short break
        clock.Advance(TimeSpan.FromMinutes(1));
        session.Tick();
        session.CurrentPhase.Should().Be(PomodoroPhase.Break);

        // Complete short break → focus
        clock.Advance(TimeSpan.FromMinutes(1));
        session.Tick();
        session.CurrentPhase.Should().Be(PomodoroPhase.Focus);

        // Complete second focus → long break
        clock.Advance(TimeSpan.FromMinutes(1));
        session.Tick();

        session.CurrentPhase.Should().Be(PomodoroPhase.LongBreak);
        session.Remaining.Should().Be(TimeSpan.FromMinutes(3));
        session.FocusCountCompleted.Should().Be(2);
    }

    [Fact]
    public void Pause_freezes_remaining_and_Resume_continues_same_phase()
    {
        var clock = CreateClock();
        var config = new PomodoroConfig(focusMinutes: 25, breakMinutes: 5, autoAdvance: true);
        var session = new PomodoroSession(clock, config);

        session.Start();
        clock.Advance(TimeSpan.FromMinutes(5));
        session.Pause();
        var remainingWhenPaused = session.Remaining;
        clock.Advance(TimeSpan.FromMinutes(10));

        session.State.Should().Be(SessionState.Paused);
        session.CurrentPhase.Should().Be(PomodoroPhase.Focus);
        session.Remaining.Should().Be(remainingWhenPaused);

        session.Resume();
        clock.Advance(TimeSpan.FromMinutes(1));

        session.State.Should().Be(SessionState.Running);
        session.CurrentPhase.Should().Be(PomodoroPhase.Focus);
        session.Remaining.Should().Be(remainingWhenPaused - TimeSpan.FromMinutes(1));
    }

    [Theory]
    [InlineData(0, 5, 15, 4)]
    [InlineData(25, 0, 15, 4)]
    [InlineData(25, 5, 0, 4)]
    [InlineData(25, 5, 15, 0)]
    [InlineData(-1, 5, 15, 4)]
    public void Invalid_config_throws(
        int focus,
        int @break,
        int longBreak,
        int every)
    {
        var act = () => new PomodoroConfig(focus, @break, longBreak, every);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
