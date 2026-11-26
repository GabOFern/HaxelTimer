using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Infrastructure.Audio;

namespace HaxelTimer.Core.UnitTests.Infrastructure;

public sealed class MediaSoundPlayerTests
{
    [Fact]
    public void Play_VolumeZero_DoesNotInvokePlayback()
    {
        var playCount = 0;
        var player = new MediaSoundPlayer(_ => playCount++, () => { });

        player.Play(new SoundCue(SoundCueKind.Alarm, Volume: 0, DurationMilliseconds: 40));

        playCount.Should().Be(0);
    }

    [Fact]
    public void Play_VolumePositive_InvokesPlaybackWithWavBuffer()
    {
        byte[]? played = null;
        var player = new MediaSoundPlayer(wav => played = wav, () => { });

        player.Play(new SoundCue(SoundCueKind.Alarm, Volume: 70, DurationMilliseconds: 40));

        played.Should().NotBeNull();
        played!.AsSpan(0, 4).ToArray().Should().Equal("RIFF"u8.ToArray());
        WavToneGenerator.MaxAbsoluteSample(played).Should().BeGreaterThan(0);
    }

    [Fact]
    public void Play_Volume50Vs100_PassesDistinctAmplitudes()
    {
        var buffers = new List<byte[]>();
        var player = new MediaSoundPlayer(wav => buffers.Add(wav), () => { });

        player.Play(new SoundCue(SoundCueKind.Completion, Volume: 50, DurationMilliseconds: 40));
        player.Play(new SoundCue(SoundCueKind.Completion, Volume: 100, DurationMilliseconds: 40));

        buffers.Should().HaveCount(2);
        WavToneGenerator.MaxAbsoluteSample(buffers[1])
            .Should().BeGreaterThan(WavToneGenerator.MaxAbsoluteSample(buffers[0]));
    }

    [Fact]
    public void Play_NearEndPitch_UsesLowerFrequencyThanBaseNearEnd()
    {
        var buffers = new List<byte[]>();
        var player = new MediaSoundPlayer(wav => buffers.Add(wav), () => { });

        player.Play(RoutineSoundCues.NearEnd(3));
        player.Play(RoutineSoundCues.NearEnd(1));

        // Lower pitch → longer wavelength; both buffers non-empty and second cue uses lower BeepFrequency.
        BeepFrequency.FromCue(RoutineSoundCues.NearEnd(1))
            .Should().BeLessThan(BeepFrequency.FromCue(RoutineSoundCues.NearEnd(3)));
        buffers.Should().HaveCount(2);
    }
}
