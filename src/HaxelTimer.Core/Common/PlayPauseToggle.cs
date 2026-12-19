namespace HaxelTimer.Core.Common;

public enum PlayPauseAction
{
    None,
    Start,
    Pause,
    Resume
}

/// <summary>Estado visual e ação do botão único Play/Pause.</summary>
public sealed record PlayPauseView(PlayPauseAction Action, string Glyph, string ToolTip, bool IsEnabled);

/// <summary>
/// Regra do botão único Play/Pause: o ícone e a ação seguem o estado da sessão,
/// então nunca se oferece "Pausar" para uma sessão já pausada nem "Retomar" para uma rodando.
/// </summary>
public static class PlayPauseToggle
{
    // Segoe Fluent Icons / MDL2
    public const string PlayGlyph = "\uE768";
    public const string PauseGlyph = "\uE769";

    public static PlayPauseAction Resolve(SessionState? state, bool canStartFromIdle) =>
        state switch
        {
            SessionState.Running => PlayPauseAction.Pause,
            SessionState.Paused => PlayPauseAction.Resume,
            SessionState.Idle when canStartFromIdle => PlayPauseAction.Start,
            _ => PlayPauseAction.None
        };

    public static PlayPauseView Describe(SessionState? state, bool canStartFromIdle)
    {
        var action = Resolve(state, canStartFromIdle);
        return action switch
        {
            PlayPauseAction.Pause => new PlayPauseView(action, PauseGlyph, "Pausar", IsEnabled: true),
            PlayPauseAction.Resume => new PlayPauseView(action, PlayGlyph, "Retomar", IsEnabled: true),
            PlayPauseAction.Start => new PlayPauseView(action, PlayGlyph, "Iniciar", IsEnabled: true),
            _ => new PlayPauseView(action, PlayGlyph, "Iniciar", IsEnabled: false)
        };
    }
}
