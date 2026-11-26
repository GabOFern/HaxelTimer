using FluentAssertions;
using HaxelTimer.Infrastructure.Audio;

namespace HaxelTimer.Core.UnitTests.Infrastructure;

public sealed class WavToneGeneratorTests
{
    [Fact]
    public void CreateSineWav_Volume100Vs50_HasDistinctPeakAmplitudes()
    {
        var loud = WavToneGenerator.CreateSineWav(880, 50, amplitude01: 1.0);
        var soft = WavToneGenerator.CreateSineWav(880, 50, amplitude01: 0.5);

        var peakLoud = WavToneGenerator.MaxAbsoluteSample(loud);
        var peakSoft = WavToneGenerator.MaxAbsoluteSample(soft);

        peakLoud.Should().BeGreaterThan(peakSoft);
        peakSoft.Should().BeGreaterThan(0);
    }

    [Fact]
    public void CreateSineWav_AmplitudeZero_ProducesSilentPcm()
    {
        var silent = WavToneGenerator.CreateSineWav(880, 40, amplitude01: 0.0);
        WavToneGenerator.MaxAbsoluteSample(silent).Should().Be(0);
    }

    [Fact]
    public void CreateSineWav_HasRiffWaveHeader()
    {
        var wav = WavToneGenerator.CreateSineWav(440, 20, 0.8);
        wav.AsSpan(0, 4).ToArray().Should().Equal("RIFF"u8.ToArray());
        wav.AsSpan(8, 4).ToArray().Should().Equal("WAVE"u8.ToArray());
    }
}
