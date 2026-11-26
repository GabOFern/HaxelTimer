namespace HaxelTimer.Core.Audio;

public interface ISoundPlayer
{
    void Play(SoundCue cue);
    void Stop();
}
