using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Focus;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.UnitTests.TestDoubles;

namespace HaxelTimer.Core.UnitTests.Focus;

public sealed class AdhdFocusSessionTests
{
    private static readonly DateTimeOffset Start = new(2024, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private const string FocusId = "focus-window";

    [Fact]
    public void Inactive_does_not_count_or_alert()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor("other");
        var player = new RecordingSoundPlayer();
        var notifier = new RecordingUserNotifier();
        var session = new AdhdFocusSession(monitor, clock, player, notifier);

        clock.Advance(TimeSpan.FromMinutes(5));
        session.Tick();

        session.IsActive.Should().BeFalse();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);
        player.PlayCalls.Should().BeEmpty();
        notifier.Notifications.Should().BeEmpty();
    }

    [Fact]
    public void Active_on_focus_window_keeps_away_at_zero()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor(FocusId);
        var session = CreateSession(monitor, clock);

        session.Start(FocusId, TimeSpan.FromSeconds(10));
        clock.Advance(TimeSpan.FromSeconds(30));
        session.Tick();

        session.IsActive.Should().BeTrue();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Losing_focus_starts_away_and_advances_with_injected_time()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor(FocusId);
        var session = CreateSession(monitor, clock);

        session.Start(FocusId, TimeSpan.FromSeconds(30));
        monitor.FocusedWindowId = "other";

        session.Tick();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);

        clock.Advance(TimeSpan.FromSeconds(7));
        session.Tick();
        session.CurrentAwayDuration.Should().Be(TimeSpan.FromSeconds(7));

        clock.Advance(TimeSpan.FromSeconds(3));
        session.Tick();
        session.CurrentAwayDuration.Should().Be(TimeSpan.FromSeconds(10));
    }

    [Fact]
    public void Regain_focus_before_limit_resets_without_alert()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor(FocusId);
        var player = new RecordingSoundPlayer();
        var notifier = new RecordingUserNotifier();
        var session = new AdhdFocusSession(monitor, clock, player, notifier);

        session.Start(FocusId, TimeSpan.FromSeconds(10));
        monitor.FocusedWindowId = "other";
        session.Tick();
        clock.Advance(TimeSpan.FromSeconds(5));
        session.Tick();

        monitor.FocusedWindowId = FocusId;
        session.Tick();

        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);
        player.PlayCalls.Should().BeEmpty();
        notifier.Notifications.Should().BeEmpty();
    }

    [Fact]
    public void Exceeding_limit_alerts_once_per_away_episode_and_rearms_after_return()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor(FocusId);
        var player = new RecordingSoundPlayer();
        var notifier = new RecordingUserNotifier();
        var session = new AdhdFocusSession(monitor, clock, player, notifier);

        session.Start(FocusId, TimeSpan.FromSeconds(5));
        monitor.FocusedWindowId = "other";
        session.Tick();

        clock.Advance(TimeSpan.FromSeconds(5));
        session.Tick();
        player.PlayCalls.Should().ContainSingle()
            .Which.Kind.Should().Be(SoundCueKind.Notification);
        notifier.Notifications.Should().ContainSingle()
            .Which.FocusWindowId.Should().Be(FocusId);

        clock.Advance(TimeSpan.FromSeconds(10));
        session.Tick();
        player.PlayCalls.Should().ContainSingle();
        notifier.Notifications.Should().ContainSingle();

        monitor.FocusedWindowId = FocusId;
        session.Tick();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);

        monitor.FocusedWindowId = "other-again";
        session.Tick();
        clock.Advance(TimeSpan.FromSeconds(5));
        session.Tick();

        player.PlayCalls.Should().HaveCount(2);
        notifier.Notifications.Should().HaveCount(2);
    }

    [Fact]
    public void Start_rejects_invalid_window_id()
    {
        var session = CreateSession(new FakeFocusMonitor(), new FakeClock(Start));

        var actNull = () => session.Start((string)null!, TimeSpan.FromSeconds(1));
        var actEmpty = () => session.Start("  ", TimeSpan.FromSeconds(1));

        actNull.Should().Throw<ArgumentException>().WithParameterName("focusWindowId");
        actEmpty.Should().Throw<ArgumentException>().WithParameterName("focusWindowId");
        session.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Start_rejects_non_positive_away_limit()
    {
        var session = CreateSession(new FakeFocusMonitor(), new FakeClock(Start));

        var actZero = () => session.Start(FocusId, TimeSpan.Zero);
        var actNegative = () => session.Start(FocusId, TimeSpan.FromSeconds(-1));

        actZero.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("awayLimit");
        actNegative.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("awayLimit");
        session.IsActive.Should().BeFalse();
    }

    [Fact]
    public void Stop_deactivates_and_clears_away()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor(FocusId);
        var session = CreateSession(monitor, clock);

        session.Start(FocusId, TimeSpan.FromSeconds(10));
        monitor.FocusedWindowId = "other";
        session.Tick();
        clock.Advance(TimeSpan.FromSeconds(3));
        session.Tick();

        session.Stop();
        clock.Advance(TimeSpan.FromMinutes(1));
        session.Tick();

        session.IsActive.Should().BeFalse();
        session.FocusWindowId.Should().BeNull();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Tick_overload_uses_provided_timestamp()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor("other");
        var session = CreateSession(monitor, clock);

        session.Start(FocusId, TimeSpan.FromSeconds(10));
        session.Tick(Start);
        session.Tick(Start.AddSeconds(4));

        session.CurrentAwayDuration.Should().Be(TimeSpan.FromSeconds(4));
        clock.UtcNow.Should().Be(Start);
    }

    [Fact]
    public void Same_process_different_title_counts_as_on_focus()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor("notepad:Other");
        var player = new RecordingSoundPlayer();
        var notifier = new RecordingUserNotifier();
        var session = new AdhdFocusSession(monitor, clock, player, notifier);

        session.Start("notepad:Doc", TimeSpan.FromSeconds(5));
        clock.Advance(TimeSpan.FromSeconds(30));
        session.Tick();

        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);
        player.PlayCalls.Should().BeEmpty();
        notifier.Notifications.Should().BeEmpty();
    }

    [Fact]
    public void Different_process_starts_away()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor("chrome:x");
        var session = CreateSession(monitor, clock);

        session.Start("notepad:Doc", TimeSpan.FromSeconds(10));
        session.Tick();
        clock.Advance(TimeSpan.FromSeconds(3));
        session.Tick();

        session.CurrentAwayDuration.Should().Be(TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void Start_allow_list_accepts_any_allowed_process_as_on_focus()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor("Obsidian:Notes");
        var session = CreateSession(monitor, clock);

        session.Start(new[] { "Obsidian", "msedge" }, TimeSpan.FromSeconds(10));
        clock.Advance(TimeSpan.FromSeconds(30));
        session.Tick();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);

        monitor.FocusedWindowId = "msedge:Docs";
        session.Tick();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);

        session.AllowedWindowIds.Should().BeEquivalentTo(new[] { "Obsidian", "msedge" });
        session.FocusWindowId.Should().Be("Obsidian");
    }

    [Fact]
    public void Start_allow_list_counts_away_when_fg_matches_none()
    {
        var clock = new FakeClock(Start);
        var monitor = new FakeFocusMonitor("Discord");
        var player = new RecordingSoundPlayer();
        var notifier = new RecordingUserNotifier();
        var session = new AdhdFocusSession(monitor, clock, player, notifier);

        session.Start(new[] { "Obsidian", "msedge" }, TimeSpan.FromSeconds(5));
        session.Tick();
        clock.Advance(TimeSpan.FromSeconds(5));
        session.Tick();

        player.PlayCalls.Should().ContainSingle();
        notifier.Notifications.Should().ContainSingle();
        session.CurrentAwayDuration.Should().Be(TimeSpan.FromSeconds(5));

        monitor.FocusedWindowId = "Obsidian:x";
        session.Tick();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);
    }

    [Fact]
    public void Start_allow_list_rejects_empty_or_whitespace_only()
    {
        var session = CreateSession(new FakeFocusMonitor(), new FakeClock(Start));

        var actEmpty = () => session.Start(Array.Empty<string>(), TimeSpan.FromSeconds(1));
        var actWhitespace = () => session.Start(new[] { "  ", "" }, TimeSpan.FromSeconds(1));

        actEmpty.Should().Throw<ArgumentException>().WithParameterName("allowedWindowIds");
        actWhitespace.Should().Throw<ArgumentException>().WithParameterName("allowedWindowIds");
        session.IsActive.Should().BeFalse();
    }

    private static AdhdFocusSession CreateSession(IFocusMonitor monitor, FakeClock clock) =>
        new(monitor, clock);
}
