namespace HaxelTimer.Core.Focus;

public interface IAdhdFocusSession
{
    bool IsActive { get; }

    string? FocusWindowId { get; }

    TimeSpan AwayLimit { get; }

    TimeSpan CurrentAwayDuration { get; }

    void Start(string focusWindowId, TimeSpan awayLimit);

    void Stop();

    void Tick();

    void Tick(DateTimeOffset now);
}
