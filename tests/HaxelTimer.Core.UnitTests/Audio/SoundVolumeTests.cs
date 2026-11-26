using FluentAssertions;
using HaxelTimer.Core.Audio;

namespace HaxelTimer.Core.UnitTests.Audio;

public sealed class SoundVolumeTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(-5, true)]
    [InlineData(1, false)]
    [InlineData(100, false)]
    public void IsSilent_MatchesNonPositiveVolumes(int volume, bool expected)
    {
        SoundVolume.IsSilent(volume).Should().Be(expected);
    }

    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(50, 0.5)]
    [InlineData(100, 1.0)]
    [InlineData(150, 1.0)]
    [InlineData(-10, 0.0)]
    public void Normalize_Maps0to100OntoUnitInterval(int volume, double expected)
    {
        SoundVolume.Normalize(volume).Should().BeApproximately(expected, 1e-9);
    }
}
