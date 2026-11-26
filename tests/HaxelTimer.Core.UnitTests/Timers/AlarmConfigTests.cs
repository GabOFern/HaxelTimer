using FluentAssertions;
using HaxelTimer.Core.Timers;

namespace HaxelTimer.Core.UnitTests.Timers;

public sealed class AlarmConfigTests
{
    [Fact]
    public void Accepts_valid_volume_and_sound()
    {
        var config = new AlarmConfig(new TimeOnly(7, 0), volume: 70, soundId: "bell");

        config.TargetTime.Should().Be(new TimeOnly(7, 0));
        config.Volume.Should().Be(70);
        config.SoundId.Should().Be("bell");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Rejects_volume_out_of_range(int volume)
    {
        var act = () => new AlarmConfig(new TimeOnly(8, 0), volume);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
