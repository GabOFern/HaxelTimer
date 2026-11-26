using System.Windows;
using System.Windows.Threading;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;

namespace HaxelTimer.App;

public partial class MainWindow : Window
{
    private readonly SystemClock _clock = new();
    private readonly StopwatchSession _stopwatch;
    private readonly DispatcherTimer _uiTimer;

    public MainWindow()
    {
        InitializeComponent();
        _stopwatch = new StopwatchSession(_clock);
        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _uiTimer.Tick += (_, _) => RefreshStopwatchDisplay();
        _uiTimer.Start();
        RefreshStopwatchDisplay();
    }

    private void StopwatchStart_Click(object sender, RoutedEventArgs e) => _stopwatch.Start();

    private void StopwatchPause_Click(object sender, RoutedEventArgs e) => _stopwatch.Pause();

    private void StopwatchResume_Click(object sender, RoutedEventArgs e) => _stopwatch.Resume();

    private void StopwatchReset_Click(object sender, RoutedEventArgs e)
    {
        _stopwatch.Reset();
        RefreshStopwatchDisplay();
    }

    private void RefreshStopwatchDisplay() =>
        StopwatchDisplay.Text = ElapsedTime.ToDisplayString(_stopwatch.Elapsed);
}
