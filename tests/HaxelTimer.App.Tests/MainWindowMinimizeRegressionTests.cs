using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using FluentAssertions;
using HaxelTimer.App;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;
using System.Windows.Threading;
using static HaxelTimer.App.Tests.WpfTestHost;
using WinForms = System.Windows.Forms;

namespace HaxelTimer.App.Tests;

public sealed class MainWindowMinimizeRegressionTests
{
    [Theory]
    [Trait("TestId", "T-MIN-02")]
    [InlineData(WindowState.Normal)]
    [InlineData(WindowState.Maximized)]
    public void T_MIN_02_RepeatedMinimizeAndRestore_NeverHidesWindow(WindowState initialState)
    {
        WithWindow(window =>
        {
            var hiddenChanges = new List<string>();
            var properties = new[]
            {
                DependencyPropertyDescriptor.FromProperty(UIElement.VisibilityProperty, typeof(MainWindow)),
                DependencyPropertyDescriptor.FromProperty(Window.ShowInTaskbarProperty, typeof(MainWindow))
            };

            void OnChanged(object? sender, EventArgs e)
            {
                if (window.Visibility != Visibility.Visible || !window.ShowInTaskbar)
                    hiddenChanges.Add($"Visibility={window.Visibility}, ShowInTaskbar={window.ShowInTaskbar}");
            }

            foreach (var property in properties)
                property.AddValueChanged(window, OnChanged);

            try
            {
                var tray = Tray(window);
                for (var cycle = 0; cycle < 5; cycle++)
                {
                    Minimize(window, native: cycle % 2 == 1);
                    AssertMinimized(window);
                    tray.Visible.Should().BeTrue();

                    Restore(window);
                    AssertRestored(window, initialState);
                }

                hiddenChanges.Should().BeEmpty();
                tray.BalloonTipText.Should().BeNullOrEmpty();
            }
            finally
            {
                foreach (var property in properties)
                    property.RemoveValueChanged(window, OnChanged);
            }
        }, initialState);
    }

    [Fact]
    [Trait("TestId", "T-MIN-02")]
    public void T_MIN_02_OnlyBalloonNotification_IsInAdhdHandler()
    {
        var root = FindRepositoryRoot();
        var sourceRoot = Path.Combine(root, "src");
        var calls = Directory.EnumerateFiles(sourceRoot, "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                        || path.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase))
            .Where(path => !Path.GetRelativePath(sourceRoot, path)
                .Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(part => part is "bin" or "obj"))
            .SelectMany(path =>
            {
                var source = File.ReadAllText(path);
                return Regex.Matches(source, @"\bShowBalloonTip\b")
                    .Select(match => (Path: path, Source: source, match.Index));
            })
            .ToList();

        calls.Should().ContainSingle("somente o alerta ADHD deve exibir notificações na bandeja");
        var call = calls[0];
        var handler = Regex.Match(call.Source, @"\bvoid\s+OnAdhdNotify\s*\([^)]*\)\s*\{");
        handler.Success.Should().BeTrue();

        var start = handler.Index + handler.Length - 1;
        var depth = 0;
        var end = -1;
        for (var i = start; i < call.Source.Length; i++)
        {
            if (call.Source[i] == '{')
                depth++;
            else if (call.Source[i] == '}' && --depth == 0)
            {
                end = i;
                break;
            }
        }

        call.Index.Should().BeGreaterThan(start);
        call.Index.Should().BeLessThan(end);
    }

    [Theory]
    [Trait("TestId", "T-MIN-03")]
    [InlineData(WindowState.Normal)]
    [InlineData(WindowState.Maximized)]
    public void T_MIN_03_TimersContinueWhileMinimized(WindowState initialState)
    {
        WithWindow(window =>
        {
            Click(window, "StopwatchToggleButton");
            var stopwatch = Field<StopwatchSession>(window, "_stopwatch");
            var uiTimer = Field<DispatcherTimer>(window, "_uiTimer");
            var clock = Field<SystemClock>(window, "_clock");

            var countdown = new CountdownSession(clock, TimeSpan.FromMinutes(1));
            countdown.Start();
            SetField(window, "_countdown", countdown);

            Minimize(window);
            AssertMinimized(window);

            var elapsedBefore = stopwatch.Elapsed;
            var remainingBefore = countdown.Remaining;
            var stopwatchDisplayBefore = Text(window, "StopwatchDisplay");
            var countdownDisplayBefore = Text(window, "CountdownDisplay");
            var ticks = 0;
            void OnTick(object? sender, EventArgs e) => ticks++;
            uiTimer.Tick += OnTick;

            try
            {
                PumpUntil(() => ticks >= 2
                    && Text(window, "StopwatchDisplay") != stopwatchDisplayBefore
                    && stopwatch.Elapsed - elapsedBefore >= TimeSpan.FromSeconds(1.1));

                AssertMinimized(window);
                uiTimer.IsEnabled.Should().BeTrue();
                ticks.Should().BeGreaterThanOrEqualTo(2);
                stopwatch.State.Should().Be(SessionState.Running);
                stopwatch.Elapsed.Should().BeGreaterThan(elapsedBefore);
                Text(window, "StopwatchDisplay").Should().NotBe(stopwatchDisplayBefore);

                countdown.State.Should().Be(SessionState.Running);
                countdown.Remaining.Should().BeLessThan(remainingBefore);
                Text(window, "CountdownDisplay").Should().NotBe(countdownDisplayBefore);

                // A conclusão exibida pela UI comprova que o timer processa o countdown minimizado.
                var shortCountdown = new CountdownSession(clock, TimeSpan.FromMilliseconds(200));
                shortCountdown.Start();
                SetField(window, "_countdown", shortCountdown);
                PumpUntil(() => Text(window, "CountdownStateDisplay") == $"Estado: {SessionState.Completed}");
                Text(window, "CountdownStateDisplay").Should().Be($"Estado: {SessionState.Completed}");
                AssertMinimized(window);
            }
            finally
            {
                uiTimer.Tick -= OnTick;
            }

            Restore(window);
            AssertRestored(window, initialState);
            stopwatch.State.Should().Be(SessionState.Running);
        }, initialState);
    }

    [Theory]
    [Trait("TestId", "T-MIN-03")]
    [InlineData(WindowState.Normal, false)]
    [InlineData(WindowState.Maximized, false)]
    [InlineData(WindowState.Normal, true)]
    [InlineData(WindowState.Maximized, true)]
    public void T_MIN_03_TrayOpenOrDoubleClick_RestoresWindow(WindowState initialState, bool doubleClick)
    {
        WithWindow(window =>
        {
            Minimize(window);
            var tray = Tray(window);
            tray.Visible.Should().BeTrue();
            tray.Icon.Should().NotBeNull();

            var items = tray.ContextMenuStrip!.Items.Cast<WinForms.ToolStripItem>().ToList();
            items.Select(item => item.Text).Should().Contain(new[] { "Abrir", "Sair" });

            if (doubleClick)
            {
                var onDoubleClick = typeof(WinForms.NotifyIcon).GetMethod(
                    "OnDoubleClick", BindingFlags.Instance | BindingFlags.NonPublic);
                onDoubleClick.Should().NotBeNull();
                var args = onDoubleClick!.GetParameters().Select(_ => (object)EventArgs.Empty).ToArray();
                onDoubleClick.Invoke(tray, args);
            }
            else
            {
                items.Single(item => item.Text == "Abrir").PerformClick();
            }

            Pump();
            // O WPF restaura uma janela previamente maximizada como maximizada,
            // mesmo quando RestoreFromTray define WindowState.Normal.
            AssertRestored(window, initialState);
            tray.Visible.Should().BeTrue();
        }, initialState);
    }

    [Theory]
    [Trait("TestId", "T-MIN-03")]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void T_MIN_03_ClosingWindow_DisposesTrayIcon(bool minimized, bool nativeClose)
    {
        WithWindow(window =>
        {
            if (minimized)
                Minimize(window);

            var tray = Tray(window);
            var disposed = 0;
            tray.Disposed += (_, _) => disposed++;
            var closed = false;
            window.Closed += (_, _) => closed = true;

            if (nativeClose)
                CloseNatively(window);
            else
                window.Close();
            Pump();

            closed.Should().BeTrue();
            disposed.Should().Be(1);
            tray.Visible.Should().BeFalse();
            Field<WinForms.NotifyIcon?>(window, "_trayIcon").Should().BeNull();
        });
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "src", "HaxelTimer.App", "MainWindow.xaml.cs")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException("Não foi possível localizar o código-fonte do HaxelTimer.");
    }
}
