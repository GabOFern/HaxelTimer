using System.Windows;
using System.Windows.Threading;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;
using HaxelTimer.Infrastructure.Audio;

namespace HaxelTimer.App;

public partial class MainWindow : Window
{
    private readonly SystemClock _clock = new();
    private readonly ISoundPlayer _soundPlayer = new BeepSoundPlayer();
    private readonly StopwatchSession _stopwatch;
    private CountdownSession? _countdown;
    private PomodoroSession? _pomodoro;
    private AlarmSession? _alarm;
    private readonly DispatcherTimer _uiTimer;

    private static readonly SoundCue CompletionCue =
        new(SoundCueKind.Completion, DurationMilliseconds: 350);

    private static readonly SoundCue PhaseCue =
        new(SoundCueKind.Notification, DurationMilliseconds: 250);

    public MainWindow()
    {
        InitializeComponent();
        _stopwatch = new StopwatchSession(_clock);
        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _uiTimer.Tick += (_, _) => OnUiTick();
        _uiTimer.Start();
        RefreshAllDisplays();
    }

    private void OnUiTick()
    {
        _countdown?.Tick();
        _pomodoro?.Tick();
        _alarm?.Tick();
        RefreshAllDisplays();
    }

    private void RefreshAllDisplays()
    {
        RefreshStopwatchDisplay();
        RefreshCountdownDisplay();
        RefreshPomodoroDisplay();
        RefreshAlarmDisplay();
    }

    // --- Cronômetro ---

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

    // --- Contagem ---

    private void CountdownStart_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParseNonNegativeInt(CountdownHours.Text, "Horas", out var hours) ||
            !TryParseNonNegativeInt(CountdownMinutes.Text, "Minutos", out var minutes) ||
            !TryParseNonNegativeInt(CountdownSeconds.Text, "Segundos", out var seconds))
            return;

        var duration = TimeSpan.FromHours(hours) + TimeSpan.FromMinutes(minutes) + TimeSpan.FromSeconds(seconds);
        if (duration <= TimeSpan.Zero)
        {
            MessageBox.Show("A duração deve ser maior que zero.", "Contagem", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            _countdown = new CountdownSession(_clock, duration, _soundPlayer, CompletionCue);
            _countdown.Start();
            RefreshCountdownDisplay();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Contagem", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CountdownPause_Click(object sender, RoutedEventArgs e) => _countdown?.Pause();

    private void CountdownResume_Click(object sender, RoutedEventArgs e) => _countdown?.Resume();

    private void CountdownCancel_Click(object sender, RoutedEventArgs e)
    {
        _countdown?.Cancel();
        RefreshCountdownDisplay();
    }

    private void RefreshCountdownDisplay()
    {
        if (_countdown is null)
        {
            CountdownDisplay.Text = "00:00:00";
            CountdownStateDisplay.Text = "Estado: Idle";
            return;
        }

        CountdownDisplay.Text = ElapsedTime.ToDisplayString(_countdown.Remaining);
        CountdownStateDisplay.Text = $"Estado: {_countdown.State}";
    }

    // --- Pomodoro ---

    private void PomodoroStart_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParsePositiveInt(PomodoroFocusMinutes.Text, "Foco (min)", out var focusMinutes) ||
            !TryParsePositiveInt(PomodoroBreakMinutes.Text, "Pausa (min)", out var breakMinutes))
            return;

        try
        {
            var config = new PomodoroConfig(
                focusMinutes,
                breakMinutes,
                autoAdvance: PomodoroAutoAdvance.IsChecked == true);
            _pomodoro = new PomodoroSession(_clock, config, _soundPlayer, PhaseCue);
            _pomodoro.Start();
            RefreshPomodoroDisplay();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Pomodoro", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void PomodoroPause_Click(object sender, RoutedEventArgs e) => _pomodoro?.Pause();

    private void PomodoroResume_Click(object sender, RoutedEventArgs e) => _pomodoro?.Resume();

    private void PomodoroCancel_Click(object sender, RoutedEventArgs e)
    {
        _pomodoro?.Cancel();
        RefreshPomodoroDisplay();
    }

    private void PomodoroConfirmNext_Click(object sender, RoutedEventArgs e)
    {
        _pomodoro?.ConfirmNextPhase();
        RefreshPomodoroDisplay();
    }

    private void RefreshPomodoroDisplay()
    {
        if (_pomodoro is null)
        {
            PomodoroPhaseDisplay.Text = "Fase: Foco";
            PomodoroDisplay.Text = "00:00:00";
            PomodoroStateDisplay.Text = "Estado: Idle";
            PomodoroConfirmNextButton.Visibility = Visibility.Collapsed;
            return;
        }

        PomodoroPhaseDisplay.Text = $"Fase: {ToPortuguesePhase(_pomodoro.CurrentPhase)}";
        PomodoroDisplay.Text = ElapsedTime.ToDisplayString(_pomodoro.Remaining);
        PomodoroStateDisplay.Text = $"Estado: {_pomodoro.State}";
        PomodoroConfirmNextButton.Visibility =
            _pomodoro.State == SessionState.WaitingNextPhase ? Visibility.Visible : Visibility.Collapsed;
    }

    private static string ToPortuguesePhase(PomodoroPhase phase) =>
        phase switch
        {
            PomodoroPhase.Focus => "Foco",
            PomodoroPhase.Break => "Pausa",
            PomodoroPhase.LongBreak => "Pausa longa",
            _ => phase.ToString()
        };

    // --- Alarme ---

    private void AlarmSchedule_Click(object sender, RoutedEventArgs e)
    {
        if (!TimeOnly.TryParse(AlarmTargetTime.Text, out var targetTime))
        {
            MessageBox.Show("Horário inválido. Use o formato HH:mm.", "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseNonNegativeInt(AlarmVolume.Text, "Volume", out var volume))
            return;

        if (volume > 100)
        {
            MessageBox.Show("Volume deve ser um inteiro entre 0 e 100.", "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            _alarm = new AlarmSession(_clock, targetTime, volume, _soundPlayer);
            _alarm.Schedule();
            RefreshAlarmDisplay();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void AlarmCancel_Click(object sender, RoutedEventArgs e)
    {
        _alarm?.Cancel();
        RefreshAlarmDisplay();
    }

    private void AlarmSilence_Click(object sender, RoutedEventArgs e)
    {
        _alarm?.Silence();
        RefreshAlarmDisplay();
    }

    private void RefreshAlarmDisplay()
    {
        if (_alarm is null)
        {
            AlarmStateDisplay.Text = "Estado: Idle";
            AlarmScheduledDisplay.Text = "Agendado: —";
            return;
        }

        AlarmStateDisplay.Text = $"Estado: {_alarm.State}";
        AlarmScheduledDisplay.Text = _alarm.ScheduledAt is { } at
            ? $"Agendado: {at.LocalDateTime:dd/MM/yyyy HH:mm:ss}"
            : "Agendado: —";
    }

    // --- Parsing ---

    private static bool TryParseNonNegativeInt(string text, string fieldName, out int value)
    {
        if (int.TryParse(text.Trim(), out value) && value >= 0)
            return true;

        MessageBox.Show($"{fieldName} deve ser um inteiro ≥ 0.", "Entrada inválida", MessageBoxButton.OK, MessageBoxImage.Warning);
        value = 0;
        return false;
    }

    private static bool TryParsePositiveInt(string text, string fieldName, out int value)
    {
        if (int.TryParse(text.Trim(), out value) && value > 0)
            return true;

        MessageBox.Show($"{fieldName} deve ser um inteiro > 0.", "Entrada inválida", MessageBoxButton.OK, MessageBoxImage.Warning);
        value = 0;
        return false;
    }
}
