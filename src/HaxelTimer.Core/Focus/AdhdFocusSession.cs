using HaxelTimer.Core.Abstractions;
using HaxelTimer.Core.Audio;

namespace HaxelTimer.Core.Focus;

public sealed class AdhdFocusSession : IAdhdFocusSession
{
    private readonly IFocusMonitor _focusMonitor;
    private readonly IClock _clock;
    private readonly ISoundPlayer? _soundPlayer;
    private readonly IUserNotifier? _userNotifier;

    private IReadOnlyList<string> _allowedWindowIds = Array.Empty<string>();
    private DateTimeOffset? _awayStartedAt;
    private bool _alertedThisEpisode;

    public AdhdFocusSession(
        IFocusMonitor focusMonitor,
        IClock clock,
        ISoundPlayer? soundPlayer = null,
        IUserNotifier? userNotifier = null)
    {
        ArgumentNullException.ThrowIfNull(focusMonitor);
        ArgumentNullException.ThrowIfNull(clock);

        _focusMonitor = focusMonitor;
        _clock = clock;
        _soundPlayer = soundPlayer;
        _userNotifier = userNotifier;
    }

    public bool IsActive { get; private set; }

    public string? FocusWindowId { get; private set; }

    public IReadOnlyList<string> AllowedWindowIds => _allowedWindowIds;

    public TimeSpan AwayLimit { get; private set; }

    public TimeSpan CurrentAwayDuration { get; private set; }

    public void Start(string focusWindowId, TimeSpan awayLimit)
    {
        if (string.IsNullOrWhiteSpace(focusWindowId))
            throw new ArgumentException("Focus window id must be non-empty.", nameof(focusWindowId));

        Start(new[] { focusWindowId }, awayLimit);
    }

    public void Start(IReadOnlyList<string> allowedWindowIds, TimeSpan awayLimit)
    {
        ArgumentNullException.ThrowIfNull(allowedWindowIds);

        var normalized = allowedWindowIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalized.Count == 0)
            throw new ArgumentException("Allowed window ids must contain at least one non-empty id.", nameof(allowedWindowIds));

        if (awayLimit <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(awayLimit), awayLimit, "Away limit must be greater than zero.");

        _allowedWindowIds = normalized;
        FocusWindowId = normalized[0];
        AwayLimit = awayLimit;
        IsActive = true;
        CurrentAwayDuration = TimeSpan.Zero;
        _awayStartedAt = null;
        _alertedThisEpisode = false;
    }

    public void Stop()
    {
        IsActive = false;
        FocusWindowId = null;
        _allowedWindowIds = Array.Empty<string>();
        AwayLimit = default;
        CurrentAwayDuration = TimeSpan.Zero;
        _awayStartedAt = null;
        _alertedThisEpisode = false;
    }

    public void Tick() => Tick(_clock.UtcNow);

    public void Tick(DateTimeOffset now)
    {
        if (!IsActive || _allowedWindowIds.Count == 0)
            return;

        var focusedId = _focusMonitor.GetFocusedWindowId();
        var onFocusWindow = _allowedWindowIds.Any(id => FocusWindowMatching.IsOnFocusTarget(focusedId, id));

        if (onFocusWindow)
        {
            _awayStartedAt = null;
            _alertedThisEpisode = false;
            CurrentAwayDuration = TimeSpan.Zero;
            return;
        }

        _awayStartedAt ??= now;
        CurrentAwayDuration = now - _awayStartedAt.Value;

        if (CurrentAwayDuration < AwayLimit || _alertedThisEpisode)
            return;

        _alertedThisEpisode = true;
        _soundPlayer?.Play(new SoundCue(SoundCueKind.Notification));
        var notifyTarget = string.Join(", ", _allowedWindowIds);
        _userNotifier?.NotifyReturnToFocus(notifyTarget, CurrentAwayDuration);
    }
}
