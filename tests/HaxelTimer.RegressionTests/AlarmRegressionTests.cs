using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;
using HaxelTimer.RegressionTests.TestDoubles;

namespace HaxelTimer.RegressionTests;

public sealed class AlarmRegressionTests
{
    [Fact]
    public void Alarm_ReachesTargetTime_FiresAndPlaysSound()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 9, 59, 59, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var session = new AlarmSession(clock, new TimeOnly(10, 0), volume: 70, player);

        session.Schedule();
        clock.Advance(TimeSpan.FromSeconds(1));
        session.Tick();

        session.State.Should().Be(SessionState.Fired);
        player.Played.Should().ContainSingle();
        player.Played[0].Kind.Should().Be(SoundCueKind.Alarm);
        player.Played[0].Volume.Should().Be(70);
    }

    [Fact]
    public void Alarm_CancelBeforeTarget_DoesNotFire()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 9, 59, 0, TimeSpan.Zero));
        var player = new RecordingSoundPlayer();
        var session = new AlarmSession(clock, new TimeOnly(10, 0), volume: 70, player);

        session.Schedule();
        session.Cancel();

        clock.Set(new DateTimeOffset(2024, 1, 1, 10, 0, 0, TimeSpan.Zero));
        session.Tick();

        session.State.Should().Be(SessionState.Cancelled);
        player.Played.Should().BeEmpty();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Alarm_InvalidVolume_IsRejected(int volume)
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 9, 0, 0, TimeSpan.Zero));

        var act = () => new AlarmSession(clock, new TimeOnly(10, 0), volume);

        act.Should().Throw<ArgumentOutOfRangeException>()
            .And.ParamName.Should().Be("volume");
    }
}
