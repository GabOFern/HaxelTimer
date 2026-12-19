using FluentAssertions;
using HaxelTimer.Core.Common;

namespace HaxelTimer.Core.UnitTests.Common;

public sealed class PlayPauseToggleTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Running_offers_pause_with_pause_glyph(bool canStartFromIdle)
    {
        var view = PlayPauseToggle.Describe(SessionState.Running, canStartFromIdle);

        view.Action.Should().Be(PlayPauseAction.Pause);
        view.Glyph.Should().Be(PlayPauseToggle.PauseGlyph);
        view.ToolTip.Should().Be("Pausar");
        view.IsEnabled.Should().BeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Paused_offers_resume_with_play_glyph(bool canStartFromIdle)
    {
        var view = PlayPauseToggle.Describe(SessionState.Paused, canStartFromIdle);

        view.Action.Should().Be(PlayPauseAction.Resume);
        view.Glyph.Should().Be(PlayPauseToggle.PlayGlyph);
        view.ToolTip.Should().Be("Retomar");
        view.IsEnabled.Should().BeTrue();
    }

    [Fact]
    public void Idle_with_start_allowed_offers_start()
    {
        var view = PlayPauseToggle.Describe(SessionState.Idle, canStartFromIdle: true);

        view.Action.Should().Be(PlayPauseAction.Start);
        view.Glyph.Should().Be(PlayPauseToggle.PlayGlyph);
        view.ToolTip.Should().Be("Iniciar");
        view.IsEnabled.Should().BeTrue();
    }

    [Fact]
    public void Idle_without_start_allowed_is_disabled()
    {
        var view = PlayPauseToggle.Describe(SessionState.Idle, canStartFromIdle: false);

        view.Action.Should().Be(PlayPauseAction.None);
        view.IsEnabled.Should().BeFalse();
    }

    [Fact]
    public void Missing_session_is_disabled_with_play_glyph()
    {
        var view = PlayPauseToggle.Describe(null, canStartFromIdle: true);

        view.Action.Should().Be(PlayPauseAction.None);
        view.Glyph.Should().Be(PlayPauseToggle.PlayGlyph);
        view.IsEnabled.Should().BeFalse();
    }

    [Theory]
    [InlineData(SessionState.Completed)]
    [InlineData(SessionState.Cancelled)]
    [InlineData(SessionState.Fired)]
    [InlineData(SessionState.Acknowledged)]
    [InlineData(SessionState.WaitingNextPhase)]
    public void Terminal_or_waiting_states_are_disabled(SessionState state)
    {
        var view = PlayPauseToggle.Describe(state, canStartFromIdle: true);

        view.Action.Should().Be(PlayPauseAction.None);
        view.IsEnabled.Should().BeFalse();
    }

    [Fact]
    public void Never_offers_pause_when_paused_nor_resume_when_running()
    {
        foreach (var state in Enum.GetValues<SessionState>())
        {
            foreach (var canStart in new[] { true, false })
            {
                var action = PlayPauseToggle.Resolve(state, canStart);

                if (state == SessionState.Paused)
                    action.Should().NotBe(PlayPauseAction.Pause);
                if (state == SessionState.Running)
                    action.Should().NotBe(PlayPauseAction.Resume);
            }
        }
    }
}
