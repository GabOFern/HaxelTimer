using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;
using HaxelTimer.Core.UnitTests.TestDoubles;

namespace HaxelTimer.Core.UnitTests.Timers;

public sealed class AlarmSessionTests
{
    [Fact]
    public void Fires_at_target_time_and_plays_sound_once()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 9, 59, 59, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var session = new AlarmSession(clock, new TimeOnly(10, 0), volume: 70, player, "bell");

        session.Schedule();
        session.State.Should().Be(SessionState.Running);

        clock.Advance(TimeSpan.FromSeconds(1));
        session.Tick();

        session.State.Should().Be(SessionState.Fired);
        player.PlayCalls.Should().ContainSingle()
            .Which.Should().Be(new SoundCue(SoundCueKind.Alarm, "bell", 70));
    }

    [Fact]
    public void Cancel_before_target_prevents_sound()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 9, 59, 59, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var session = new AlarmSession(clock, new TimeOnly(10, 0), volume: 70, player);

        session.Schedule();
        session.Cancel();
        clock.Advance(TimeSpan.FromSeconds(1));
        session.Tick();

        session.State.Should().Be(SessionState.Cancelled);
        session.ScheduledAt.Should().BeNull();
        player.PlayCalls.Should().BeEmpty();
        player.StopCallCount.Should().Be(1);
    }

    [Fact]
    public void Silence_after_fire_stops_audio_and_acknowledges()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 9, 59, 59, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var session = new AlarmSession(clock, new TimeOnly(10, 0), volume: 50, player);

        session.Schedule();
        clock.Advance(TimeSpan.FromSeconds(1));
        session.Tick();
        session.Silence();

        session.State.Should().Be(SessionState.Acknowledged);
        player.StopCallCount.Should().Be(1);
    }

    [Fact]
    public void Acknowledge_is_alias_for_Silence()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 9, 59, 59, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var session = new AlarmSession(clock, new TimeOnly(10, 0), volume: 50, player);

        session.Schedule();
        clock.Advance(TimeSpan.FromSeconds(1));
        session.Tick();
        session.Acknowledge();

        session.State.Should().Be(SessionState.Acknowledged);
        player.StopCallCount.Should().Be(1);
    }

    [Fact]
    public void Schedule_when_target_already_passed_uses_next_day()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 11, 0, 0, TimeSpan.Zero));
        var session = new AlarmSession(clock, new TimeOnly(10, 0), volume: 0);

        session.Schedule();

        session.ScheduledAt.Should().Be(
            new DateTimeOffset(2024, 1, 2, 10, 0, 0, TimeSpan.Zero));
        session.State.Should().Be(SessionState.Running);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Alarm_VolumeOutOfRange_Throws(int volume)
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 9, 0, 0, TimeSpan.Zero));

        var act = () => new AlarmSession(clock, new TimeOnly(10, 0), volume);

        act.Should().Throw<ArgumentOutOfRangeException>()
            .And.ParamName.Should().Be("volume");
    }

    [Fact]
    public void Alarm_SilenceWhileScheduled_DoesNotAcknowledge()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 9, 59, 59, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var session = new AlarmSession(clock, new TimeOnly(10, 0), volume: 50, player);

        session.Schedule();
        session.State.Should().Be(SessionState.Running);

        session.Silence();

        session.State.Should().Be(SessionState.Running);
        player.StopCallCount.Should().Be(0);
        player.PlayCalls.Should().BeEmpty();
    }
}
