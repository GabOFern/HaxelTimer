using FluentAssertions;
using HaxelTimer.Core.Timers;

namespace HaxelTimer.Core.UnitTests.Timers;

public sealed class CountdownConfigTests
{
    [Fact]
    public void Accepts_positive_duration()
    {
        var config = new CountdownConfig(TimeSpan.FromSeconds(30), completionSoundId: "chime", completionVolume: 80);

        config.Duration.Should().Be(TimeSpan.FromSeconds(30));
        config.CompletionSoundId.Should().Be("chime");
        config.CompletionVolume.Should().Be(80);
    }

    [Fact]
    public void Rejects_zero_or_negative_duration()
    {
        var act = () => new CountdownConfig(TimeSpan.Zero);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
