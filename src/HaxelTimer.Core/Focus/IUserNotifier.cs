namespace HaxelTimer.Core.Focus;

public interface IUserNotifier
{
    void NotifyReturnToFocus(string focusWindowId, TimeSpan awayDuration);
}
