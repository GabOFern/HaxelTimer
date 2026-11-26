namespace HaxelTimer.Core.Routines;

public enum RoutineRunState
{
    Idle,
    RunningStep,
    AwaitingAdvance,
    Completed,
    Stopped
}
