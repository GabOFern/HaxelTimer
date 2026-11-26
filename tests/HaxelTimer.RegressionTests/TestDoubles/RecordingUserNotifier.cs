using HaxelTimer.Core.Focus;

namespace HaxelTimer.RegressionTests.TestDoubles;

public sealed class RecordingUserNotifier : IUserNotifier
{
    private readonly List<(string FocusWindowId, TimeSpan AwayDuration)> _notifications = [];

    public IReadOnlyList<(string FocusWindowId, TimeSpan AwayDuration)> Notifications => _notifications;

    public void NotifyReturnToFocus(string focusWindowId, TimeSpan awayDuration) =>
        _notifications.Add((focusWindowId, awayDuration));
}
