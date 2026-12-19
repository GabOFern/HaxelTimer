using FluentAssertions;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;

namespace HaxelTimer.RegressionTests;

public sealed class PlayPauseRegressionTests
{
    [Fact]
    public void PlayPause_StopwatchCycle_TogglesStartPauseResume()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var session = new StopwatchSession(clock);

        Press(session).Should().Be(PlayPauseAction.Start);
        session.State.Should().Be(SessionState.Running);
        PlayPauseToggle.Describe(session.State, canStartFromIdle: true).Glyph
            .Should().Be(PlayPauseToggle.PauseGlyph);

        clock.Advance(TimeSpan.FromSeconds(10));
        Press(session).Should().Be(PlayPauseAction.Pause);
        session.State.Should().Be(SessionState.Paused);
        PlayPauseToggle.Describe(session.State, canStartFromIdle: true).Glyph
            .Should().Be(PlayPauseToggle.PlayGlyph);

        clock.Advance(TimeSpan.FromSeconds(30));
        Press(session).Should().Be(PlayPauseAction.Resume);
        session.State.Should().Be(SessionState.Running);

        clock.Advance(TimeSpan.FromSeconds(5));
        session.Elapsed.Should().Be(TimeSpan.FromSeconds(15));
    }

    [Fact]
    public void PlayPause_CountdownPaused_SingleButtonResumesInsteadOfPausingAgain()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var session = new CountdownSession(clock, TimeSpan.FromMinutes(1));
        session.Start();
        session.Pause();

        PlayPauseToggle.Resolve(session.State, canStartFromIdle: false)
            .Should().Be(PlayPauseAction.Resume);
    }

    private static PlayPauseAction Press(StopwatchSession session)
    {
        var action = PlayPauseToggle.Resolve(session.State, canStartFromIdle: true);
        switch (action)
        {
            case PlayPauseAction.Start:
                session.Start();
                break;
            case PlayPauseAction.Pause:
                session.Pause();
                break;
            case PlayPauseAction.Resume:
                session.Resume();
                break;
        }

        return action;
    }
}
