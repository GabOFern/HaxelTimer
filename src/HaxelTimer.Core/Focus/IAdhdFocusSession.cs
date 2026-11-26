namespace HaxelTimer.Core.Focus;

public interface IAdhdFocusSession
{
    bool IsActive { get; }

    /// <summary>First allowed window id (compat); prefer <see cref="AllowedWindowIds"/>.</summary>
    string? FocusWindowId { get; }

    IReadOnlyList<string> AllowedWindowIds { get; }

    TimeSpan AwayLimit { get; }

    TimeSpan CurrentAwayDuration { get; }

    void Start(string focusWindowId, TimeSpan awayLimit);

    void Start(IReadOnlyList<string> allowedWindowIds, TimeSpan awayLimit);

    void Stop();

    void Tick();

    void Tick(DateTimeOffset now);
}
