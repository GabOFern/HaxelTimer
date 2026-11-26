using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Infrastructure.Audio;

namespace HaxelTimer.RegressionTests;

public sealed class AudioRegressionTests
{
    [Fact]
    public void Beep_LowerPitchNearEnd_MapsToLowerFrequencyThanBase()
    {
        var baseCue = RoutineSoundCues.NearEnd(3);
        var lowCue = RoutineSoundCues.NearEnd(1);

        BeepFrequency.FromCue(lowCue).Should().BeLessThan(BeepFrequency.FromCue(baseCue));
    }

    [Fact]
    public void Beep_StartSequenceThird_IsHigherAndLongerThanFirst()
    {
        var seq = RoutineSoundCues.StartSequence();
        BeepFrequency.FromCue(seq[2]).Should().BeGreaterThan(BeepFrequency.FromCue(seq[0]));
        BeepFrequency.ResolveDurationMs(seq[2]).Should().BeGreaterThan(BeepFrequency.ResolveDurationMs(seq[0]));
    }

    [Fact]
    public void BeepSoundPlayer_VolumeZero_DoesNotThrow()
    {
        var player = new BeepSoundPlayer();
        var act = () => player.Play(new SoundCue(SoundCueKind.Alarm, Volume: 0, DurationMilliseconds: 50));
        act.Should().NotThrow();
        player.Stop();
    }

    [Fact]
    public void Alarm_VolumeZero_DoesNotPlayAudible()
    {
        var playCount = 0;
        var player = new MediaSoundPlayer(_ => playCount++, () => { });

        player.Play(new SoundCue(SoundCueKind.Alarm, Volume: 0, DurationMilliseconds: 50));
        player.Stop();

        playCount.Should().Be(0);
    }

    [Fact]
    public void MediaSoundPlayer_VolumeHalfVsFull_EmitsDistinctAmplitudes()
    {
        var buffers = new List<byte[]>();
        var player = new MediaSoundPlayer(wav => buffers.Add(wav), () => { });

        player.Play(new SoundCue(SoundCueKind.Alarm, Volume: 50, DurationMilliseconds: 40));
        player.Play(new SoundCue(SoundCueKind.Alarm, Volume: 100, DurationMilliseconds: 40));
        player.Stop();

        buffers.Should().HaveCount(2);
        WavToneGenerator.MaxAbsoluteSample(buffers[1])
            .Should().BeGreaterThan(WavToneGenerator.MaxAbsoluteSample(buffers[0]));
    }
}
