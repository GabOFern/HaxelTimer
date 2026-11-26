using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;
using HaxelTimer.Core.UnitTests.TestDoubles;

namespace HaxelTimer.Core.UnitTests.Timers;

public sealed class CountdownSessionTests
{
    private static FakeClock CreateClock() =>
        new(new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero));

    private static SoundCue CompletionCue => new(SoundCueKind.Completion, "done", 80);

    [Fact]
    public void Completing_plays_sound_once()
    {
        var clock = CreateClock();
        var player = new RecordingSoundPlayer();
        var session = new CountdownSession(clock, TimeSpan.FromSeconds(10), player, CompletionCue);

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(10));
        session.Tick();

        session.State.Should().Be(SessionState.Completed);
        session.Remaining.Should().Be(TimeSpan.Zero);
        player.PlayCalls.Should().ContainSingle()
            .Which.Should().Be(CompletionCue);

        clock.Advance(TimeSpan.FromSeconds(1));
        session.Tick();
        player.PlayCalls.Should().HaveCount(1);
    }

    [Fact]
    public void Pause_freezes_remaining_while_time_advances()
    {
        var clock = CreateClock();
        var session = new CountdownSession(clock, TimeSpan.FromSeconds(30));

        session.Start();
        session.Pause();
        clock.Advance(TimeSpan.FromSeconds(20));

        session.State.Should().Be(SessionState.Paused);
        session.Remaining.Should().Be(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public void Resume_then_complete_reaches_Completed()
    {
        var clock = CreateClock();
        var player = new RecordingSoundPlayer();
        var session = new CountdownSession(clock, TimeSpan.FromSeconds(10), player, CompletionCue);

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(4));
        session.Pause();
        session.Resume();
        clock.Advance(TimeSpan.FromSeconds(6));
        session.Tick();

        session.State.Should().Be(SessionState.Completed);
        player.PlayCalls.Should().ContainSingle();
    }

    [Fact]
    public void Cancel_stops_without_playing_completion_sound()
    {
        var clock = CreateClock();
        var player = new RecordingSoundPlayer();
        var session = new CountdownSession(clock, TimeSpan.FromSeconds(10), player, CompletionCue);

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(3));
        session.Cancel();
        clock.Advance(TimeSpan.FromSeconds(10));
        session.Tick();

        session.State.Should().Be(SessionState.Cancelled);
        player.PlayCalls.Should().BeEmpty();
        player.StopCallCount.Should().Be(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Duration_less_than_or_equal_to_zero_throws(int seconds)
    {
        var clock = CreateClock();

        var act = () => new CountdownSession(clock, TimeSpan.FromSeconds(seconds));

        act.Should().Throw<ArgumentOutOfRangeException>()
            .And.ParamName.Should().Be("duration");
    }

    [Fact]
    public void Countdown_StartAfterCompleted_Throws_UnlessReset()
    {
        var clock = CreateClock();
        var session = new CountdownSession(clock, TimeSpan.FromSeconds(5));

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(5));
        session.Tick();
        session.State.Should().Be(SessionState.Completed);

        var startAfterCompleted = () => session.Start();
        startAfterCompleted.Should().Throw<InvalidOperationException>();

        session.Reset();
        session.State.Should().Be(SessionState.Idle);

        session.Start();
        session.State.Should().Be(SessionState.Running);
        session.Remaining.Should().Be(TimeSpan.FromSeconds(5));
    }
}
