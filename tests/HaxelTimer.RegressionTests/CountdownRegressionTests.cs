using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;
using HaxelTimer.RegressionTests.TestDoubles;

namespace HaxelTimer.RegressionTests;

public sealed class CountdownRegressionTests
{
    [Fact]
    public void Countdown_ReachesZero_PlaysCompletionSoundOnce()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var cue = new SoundCue(SoundCueKind.Completion, "done", 80);
        var session = new CountdownSession(clock, TimeSpan.FromSeconds(10), player, cue);

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(10));
        session.Tick();

        session.State.Should().Be(SessionState.Completed);
        session.Remaining.Should().Be(TimeSpan.Zero);
        player.Played.Should().ContainSingle()
            .Which.Should().Be(cue);

        clock.Advance(TimeSpan.FromSeconds(1));
        session.Tick();
        player.Played.Should().ContainSingle();
    }

    [Fact]
    public void Countdown_CancelWhileRunning_DoesNotPlaySound()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var cue = new SoundCue(SoundCueKind.Completion);
        var session = new CountdownSession(clock, TimeSpan.FromSeconds(30), player, cue);

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(5));
        session.Cancel();

        clock.Advance(TimeSpan.FromSeconds(100));
        session.Tick();

        session.State.Should().Be(SessionState.Cancelled);
        player.Played.Should().BeEmpty();
    }

    [Fact]
    public void Countdown_Completed_RequiresResetBeforeRestart()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var session = new CountdownSession(clock, TimeSpan.FromSeconds(10));

        session.Start();
        clock.Advance(TimeSpan.FromSeconds(10));
        session.Tick();
        session.State.Should().Be(SessionState.Completed);

        var restartWithoutReset = () => session.Start();
        restartWithoutReset.Should().Throw<InvalidOperationException>();

        session.Reset();
        session.Start();

        session.State.Should().Be(SessionState.Running);
        session.Remaining.Should().Be(TimeSpan.FromSeconds(10));
    }
}
