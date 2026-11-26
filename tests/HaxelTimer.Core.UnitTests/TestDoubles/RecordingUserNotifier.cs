namespace HaxelTimer.Core.UnitTests.TestDoubles;

public sealed class RecordingUserNotifier : HaxelTimer.Core.Focus.IUserNotifier
{
    public List<(string FocusWindowId, TimeSpan AwayDuration)> Notifications { get; } = [];

    public void NotifyReturnToFocus(string focusWindowId, TimeSpan awayDuration) =>
        Notifications.Add((focusWindowId, awayDuration));
}
