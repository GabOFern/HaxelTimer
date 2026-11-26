using HaxelTimer.Core.Audio;

namespace HaxelTimer.Core.UnitTests.TestDoubles;

public sealed class RecordingSoundPlayer : ISoundPlayer
{
    public List<SoundCue> PlayCalls { get; } = [];
    public int StopCallCount { get; private set; }

    public void Play(SoundCue cue) => PlayCalls.Add(cue);

    public void Stop() => StopCallCount++;
}
