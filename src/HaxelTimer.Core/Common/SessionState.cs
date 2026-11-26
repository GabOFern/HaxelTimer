namespace HaxelTimer.Core.Common;

public enum SessionState
{
    Idle,
    Running,
    Paused,
    Completed,
    Cancelled,
    Fired,
    Acknowledged,
    WaitingNextPhase
}
