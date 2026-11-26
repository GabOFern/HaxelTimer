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
}
