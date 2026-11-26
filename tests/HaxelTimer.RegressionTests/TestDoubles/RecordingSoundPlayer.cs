using HaxelTimer.Core.Audio;

namespace HaxelTimer.RegressionTests.TestDoubles;

public sealed class RecordingSoundPlayer : ISoundPlayer
{
    private readonly List<SoundCue> _played = [];
    private int _stopCount;

    public IReadOnlyList<SoundCue> Played => _played;

    public int StopCount => _stopCount;

    public void Play(SoundCue cue)
    {
        ArgumentNullException.ThrowIfNull(cue);
        _played.Add(cue);
    }

    public void Stop() => _stopCount++;

    public void Clear()
    {
        _played.Clear();
        _stopCount = 0;
    }
}
