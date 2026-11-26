namespace HaxelTimer.Core.Focus;

/// <summary>
/// <see cref="IUserNotifier"/> that forwards to a callback — App/UI wires MessageBox or toast without Core UI deps.
/// </summary>
public sealed class ActionUserNotifier : IUserNotifier
{
    private readonly Action<string, TimeSpan> _onNotify;

    public ActionUserNotifier(Action<string, TimeSpan> onNotify)
    {
        ArgumentNullException.ThrowIfNull(onNotify);
        _onNotify = onNotify;
    }

    public void NotifyReturnToFocus(string focusWindowId, TimeSpan awayDuration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(focusWindowId);
        _onNotify(focusWindowId, awayDuration);
    }
}
