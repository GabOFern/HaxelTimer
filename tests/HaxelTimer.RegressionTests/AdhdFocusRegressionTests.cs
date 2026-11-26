using System.Runtime.Versioning;
using FluentAssertions;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Focus;
using HaxelTimer.Core.Time;
using HaxelTimer.Infrastructure.Focus;
using HaxelTimer.RegressionTests.TestDoubles;

namespace HaxelTimer.RegressionTests;

public sealed class AdhdFocusRegressionTests
{
    [Fact]
    public void Adhd_WithFakeMonitor_StillAlerts()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var monitor = new FakeFocusMonitor("focus");
        var player = new RecordingSoundPlayer();
        var notifier = new RecordingUserNotifier();
        var session = new AdhdFocusSession(monitor, clock, player, notifier);

        session.Start("focus", TimeSpan.FromSeconds(5));
        monitor.FocusedWindowId = "browser";
        session.Tick();

        clock.Advance(TimeSpan.FromSeconds(5));
        session.Tick();
        clock.Advance(TimeSpan.FromSeconds(20));
        session.Tick();

        player.Played.Should().ContainSingle()
            .Which.Kind.Should().Be(SoundCueKind.Notification);
        notifier.Notifications.Should().ContainSingle()
            .Which.FocusWindowId.Should().Be("focus");
        session.CurrentAwayDuration.Should().Be(TimeSpan.FromSeconds(25));
    }

    [Fact]
    public void Adhd_AwayExceedsLimit_AlertsOnce()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var monitor = new FakeFocusMonitor("focus");
        var player = new RecordingSoundPlayer();
        var notifier = new RecordingUserNotifier();
        var session = new AdhdFocusSession(monitor, clock, player, notifier);

        session.Start("focus", TimeSpan.FromSeconds(5));
        monitor.FocusedWindowId = "browser";
        session.Tick();

        clock.Advance(TimeSpan.FromSeconds(5));
        session.Tick();
        clock.Advance(TimeSpan.FromSeconds(20));
        session.Tick();

        player.Played.Should().ContainSingle()
            .Which.Kind.Should().Be(SoundCueKind.Notification);
        notifier.Notifications.Should().ContainSingle()
            .Which.FocusWindowId.Should().Be("focus");
        session.CurrentAwayDuration.Should().Be(TimeSpan.FromSeconds(25));
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void Win32FocusMonitor_GetFocusedWindowId_DoesNotThrow()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var monitor = new Win32FocusMonitor();
        var act = () => monitor.GetFocusedWindowId();
        act.Should().NotThrow();
    }

    [Fact]
    public void Adhd_ReturnBeforeLimit_NoAlert()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var monitor = new FakeFocusMonitor("focus");
        var player = new RecordingSoundPlayer();
        var notifier = new RecordingUserNotifier();
        var session = new AdhdFocusSession(monitor, clock, player, notifier);

        session.Start("focus", TimeSpan.FromSeconds(10));
        monitor.FocusedWindowId = "browser";
        session.Tick();
        clock.Advance(TimeSpan.FromSeconds(4));
        session.Tick();

        monitor.FocusedWindowId = "focus";
        session.Tick();

        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);
        player.Played.Should().BeEmpty();
        notifier.Notifications.Should().BeEmpty();
    }

    [Fact]
    public void Adhd_ProcessMatch_SameProcessDifferentTitle_NoAlert()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var monitor = new FakeFocusMonitor("notepad:Other");
        var player = new RecordingSoundPlayer();
        var notifier = new RecordingUserNotifier();
        var session = new AdhdFocusSession(monitor, clock, player, notifier);

        session.Start("notepad:Doc", TimeSpan.FromSeconds(5));
        clock.Advance(TimeSpan.FromSeconds(30));
        session.Tick();

        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);
        player.Played.Should().BeEmpty();
        notifier.Notifications.Should().BeEmpty();
    }

    [Fact]
    public void Adhd_AllowList_AnyAllowedProcess_NoAway()
    {
        var clock = new FakeClock(new DateTimeOffset(2024, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var monitor = new FakeFocusMonitor("Obsidian:Vault");
        var player = new RecordingSoundPlayer();
        var notifier = new RecordingUserNotifier();
        var session = new AdhdFocusSession(monitor, clock, player, notifier);

        session.Start(new[] { "Obsidian", "msedge", "Code" }, TimeSpan.FromSeconds(5));
        clock.Advance(TimeSpan.FromSeconds(30));
        session.Tick();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);

        monitor.FocusedWindowId = "msedge:PDF";
        session.Tick();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);

        monitor.FocusedWindowId = "Code:Main";
        session.Tick();
        session.CurrentAwayDuration.Should().Be(TimeSpan.Zero);

        player.Played.Should().BeEmpty();
        notifier.Notifications.Should().BeEmpty();
    }

    [Fact]
    [SupportedOSPlatform("windows")]
    public void Win32OpenWindowEnumerator_ListOpenWindows_DoesNotThrow()
    {
        if (!OperatingSystem.IsWindows())
            return;

        var enumerator = new Win32OpenWindowEnumerator();
        IReadOnlyList<OpenWindowInfo>? windows = null;
        var act = () => windows = enumerator.ListOpenWindows();
        act.Should().NotThrow();
        windows.Should().NotBeNull();
        windows!.Should().BeInAscendingOrder(w => w.ProcessName, StringComparer.OrdinalIgnoreCase);
        foreach (var window in windows)
        {
            window.WindowId.Should().NotBeNullOrWhiteSpace();
            window.ProcessName.Should().NotBeNullOrWhiteSpace();
            window.Title.Should().NotBeNullOrWhiteSpace();
            window.Display.Should().Contain(window.ProcessName);
        }
    }
}
