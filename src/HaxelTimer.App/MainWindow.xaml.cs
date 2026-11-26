using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Configs;
using HaxelTimer.Core.Focus;
using HaxelTimer.Core.Routines;
using HaxelTimer.Core.Time;
using HaxelTimer.Core.Timers;
using HaxelTimer.Infrastructure.Audio;
using HaxelTimer.Infrastructure.Focus;
using HaxelTimer.Infrastructure.Persistence;
using WinForms = System.Windows.Forms;
using MessageBox = System.Windows.MessageBox;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;

namespace HaxelTimer.App;

public partial class MainWindow : Window
{
    private const int RoutineAdvanceHotkeyId = 0x4838; // 'H8'
    private const int VkF8 = 0x77;
    private const int ModNoRepeat = 0x4000;
    private const int WmHotkey = 0x0312;

    private static readonly JsonSerializerOptions PresetJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly SystemClock _clock = new();
    private readonly ISoundPlayer _soundPlayer = new BeepSoundPlayer();
    private readonly IConfigRepository _configRepository = new JsonConfigRepository(JsonConfigRepository.DefaultFilePath);
    private readonly StopwatchSession _stopwatch;
    private readonly RoutineRunner _routineRunner;
    private readonly Win32FocusMonitor _focusMonitor = new();
    private readonly IOpenWindowEnumerator _openWindowEnumerator = new Win32OpenWindowEnumerator();
    private readonly AdhdFocusSession _adhdSession;
    private readonly ObservableCollection<RoutineStepItem> _routineSteps = new();
    private readonly ObservableCollection<OpenWindowInfo> _adhdWindows = new();
    private CountdownSession? _countdown;
    private PomodoroSession? _pomodoro;
    private AlarmSession? _alarm;
    private readonly DispatcherTimer _uiTimer;
    private string _adhdLastNotification = "—";
    private HwndSource? _hwndSource;
    private bool _routineAdvanceHotkeyRegistered;
    private WinForms.NotifyIcon? _trayIcon;

    private static readonly SoundCue CompletionCue =
        new(SoundCueKind.Completion, DurationMilliseconds: 350);

    private static readonly SoundCue PhaseCue =
        new(SoundCueKind.Notification, DurationMilliseconds: 250);

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += MainWindow_SourceInitialized;
        _stopwatch = new StopwatchSession(_clock);
        _routineRunner = new RoutineRunner(_clock, _soundPlayer);
        _adhdSession = new AdhdFocusSession(
            _focusMonitor,
            _clock,
            _soundPlayer,
            new ActionUserNotifier(OnAdhdNotify));

        InitializeTrayIcon();
        RoutineStepsList.ItemsSource = _routineSteps;
        AdhdWindowList.ItemsSource = _adhdWindows;
        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _uiTimer.Tick += (_, _) => OnUiTick();
        _uiTimer.Start();
        RefreshAllDisplays();
        RefreshAdhdWindowList();
        _ = RefreshPresetListAsync();
    }

    // --- System tray ---

    private void InitializeTrayIcon()
    {
        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("Abrir", image: null, onClick: (_, _) => Dispatcher.Invoke(RestoreFromTray));
        menu.Items.Add("Sair", image: null, onClick: (_, _) => Dispatcher.Invoke(ShutdownApp));

        _trayIcon = new WinForms.NotifyIcon
        {
            Text = "HaxelTimer",
            Icon = System.Drawing.SystemIcons.Application,
            Visible = true,
            ContextMenuStrip = menu
        };
        _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(RestoreFromTray);
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private static void ShutdownApp() => System.Windows.Application.Current.Shutdown();

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState != WindowState.Minimized)
            return;

        Hide();
        _trayIcon?.ShowBalloonTip(
            2500,
            "HaxelTimer",
            "HaxelTimer na bandeja",
            WinForms.ToolTipIcon.Info);
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_trayIcon is null)
            return;

        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _trayIcon = null;
    }

    private void OnUiTick()
    {
        _countdown?.Tick();
        _pomodoro?.Tick();
        _alarm?.Tick();
        _routineRunner.Tick();
        _adhdSession.Tick();
        RefreshAllDisplays();
    }

    private void RefreshAllDisplays()
    {
        RefreshStopwatchDisplay();
        RefreshCountdownDisplay();
        RefreshPomodoroDisplay();
        RefreshAlarmDisplay();
        RefreshRoutineDisplay();
        RefreshAdhdDisplay();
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

    private void CountdownStart_Click(object sender, RoutedEventArgs e) => StartCountdownFromInputs();

    private void CountdownPause_Click(object sender, RoutedEventArgs e) => _countdown?.Pause();

    private void CountdownResume_Click(object sender, RoutedEventArgs e) => _countdown?.Resume();

    private void CountdownCancel_Click(object sender, RoutedEventArgs e)
    {
        _countdown?.Cancel();
        RefreshCountdownDisplay();
    }

    private bool StartCountdownFromInputs()
    {
        if (!TryParseNonNegativeInt(CountdownHours.Text, "Horas", out var hours) ||
            !TryParseNonNegativeInt(CountdownMinutes.Text, "Minutos", out var minutes) ||
            !TryParseNonNegativeInt(CountdownSeconds.Text, "Segundos", out var seconds))
            return false;

        var duration = TimeSpan.FromHours(hours) + TimeSpan.FromMinutes(minutes) + TimeSpan.FromSeconds(seconds);
        if (duration <= TimeSpan.Zero)
        {
            MessageBox.Show("A duração deve ser maior que zero.", "Contagem", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        try
        {
            _countdown = new CountdownSession(_clock, duration, _soundPlayer, CompletionCue);
            _countdown.Start();
            RefreshCountdownDisplay();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Contagem", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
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

    private void PomodoroStart_Click(object sender, RoutedEventArgs e) => StartPomodoroFromInputs();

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

    private bool StartPomodoroFromInputs()
    {
        if (!TryParsePositiveInt(PomodoroFocusMinutes.Text, "Foco (min)", out var focusMinutes) ||
            !TryParsePositiveInt(PomodoroBreakMinutes.Text, "Pausa (min)", out var breakMinutes))
            return false;

        try
        {
            var config = new PomodoroConfig(
                focusMinutes,
                breakMinutes,
                autoAdvance: PomodoroAutoAdvance.IsChecked == true);
            _pomodoro = new PomodoroSession(_clock, config, _soundPlayer, PhaseCue);
            _pomodoro.Start();
            RefreshPomodoroDisplay();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Pomodoro", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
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

    private void AlarmSchedule_Click(object sender, RoutedEventArgs e) => ScheduleAlarmFromInputs();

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

    private bool ScheduleAlarmFromInputs()
    {
        if (!TimeOnly.TryParse(AlarmTargetTime.Text, out var targetTime))
        {
            MessageBox.Show("Horário inválido. Use o formato HH:mm.", "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!TryParseNonNegativeInt(AlarmVolume.Text, "Volume", out var volume))
            return false;

        if (volume > 100)
        {
            MessageBox.Show("Volume deve ser um inteiro entre 0 e 100.", "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        try
        {
            _alarm = new AlarmSession(_clock, targetTime, volume, _soundPlayer);
            _alarm.Schedule();
            RefreshAlarmDisplay();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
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

    // --- Rotina ---

    private void RoutineAddStep_Click(object sender, RoutedEventArgs e)
    {
        var name = RoutineStepName.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Informe o nome do passo.", "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseNonNegativeInt(RoutineStepMinutes.Text, "Minutos do passo", out var minutes) ||
            !TryParseNonNegativeInt(RoutineStepSeconds.Text, "Segundos do passo", out var seconds))
            return;

        var duration = TimeSpan.FromMinutes(minutes) + TimeSpan.FromSeconds(seconds);
        if (duration <= TimeSpan.Zero)
        {
            MessageBox.Show("A duração do passo deve ser maior que zero.", "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _routineSteps.Add(new RoutineStepItem(name, minutes, seconds));
    }

    private void RoutineRemoveStep_Click(object sender, RoutedEventArgs e)
    {
        if (RoutineStepsList.SelectedItem is RoutineStepItem selected)
            _routineSteps.Remove(selected);
    }

    private void RoutineStart_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!TryBuildRoutineDefinition(out var definition))
                return;

            if (_routineRunner.State is RoutineRunState.RunningStep or RoutineRunState.AwaitingAdvance)
                _routineRunner.Stop();

            _routineRunner.Load(definition);
            _routineRunner.Start();
            RefreshRoutineDisplay();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RoutineStop_Click(object sender, RoutedEventArgs e)
    {
        _routineRunner.Stop();
        RefreshRoutineDisplay();
    }

    private void RoutineAdvance_Click(object sender, RoutedEventArgs e) => TryRoutineAdvance();

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F8)
        {
            if (TryRoutineAdvance())
                e.Handled = true;
            return;
        }

        if (e.Key == Key.F9)
        {
            if (TryToggleStopwatchPauseResume())
                e.Handled = true;
        }
    }

    /// <summary>
    /// F9: Running → Pause; Paused → Resume; Idle/other → no-op.
    /// </summary>
    private bool TryToggleStopwatchPauseResume()
    {
        if (_stopwatch.State == SessionState.Running)
        {
            _stopwatch.Pause();
            RefreshStopwatchDisplay();
            return true;
        }

        if (_stopwatch.State == SessionState.Paused)
        {
            _stopwatch.Resume();
            RefreshStopwatchDisplay();
            return true;
        }

        return false;
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        var helper = new WindowInteropHelper(this);
        _hwndSource = HwndSource.FromHwnd(helper.Handle);
        _hwndSource?.AddHook(WndProc);
        SyncRoutineAdvanceHotkeyRegistration();
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        UnregisterRoutineAdvanceHotkey();
        if (_hwndSource is not null)
        {
            _hwndSource.RemoveHook(WndProc);
            _hwndSource = null;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == RoutineAdvanceHotkeyId)
        {
            TryRoutineAdvance();
            handled = true;
        }

        return IntPtr.Zero;
    }

    /// <summary>
    /// Same path as Prosseguir: only advances when <see cref="RoutineRunState.AwaitingAdvance"/>.
    /// </summary>
    private bool TryRoutineAdvance()
    {
        if (_routineRunner.State != RoutineRunState.AwaitingAdvance)
            return false;

        try
        {
            _routineRunner.Advance();
            RefreshRoutineDisplay();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    private bool TryBuildRoutineDefinition(out RoutineDefinition definition)
    {
        definition = null!;
        var name = RoutineName.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Informe o nome da rotina.", "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (_routineSteps.Count == 0)
        {
            MessageBox.Show("Adicione ao menos um passo.", "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        try
        {
            var steps = _routineSteps
                .Select(s => new RoutineStep(s.Name, TimeSpan.FromMinutes(s.Minutes) + TimeSpan.FromSeconds(s.Seconds)))
                .ToList();
            definition = new RoutineDefinition(name, steps);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    private void ApplyRoutineStepsToUi(string name, IEnumerable<RoutineStepItem> steps)
    {
        RoutineName.Text = name;
        _routineSteps.Clear();
        foreach (var step in steps)
            _routineSteps.Add(step);
    }

    private bool LoadRoutineFromUiAndStart()
    {
        try
        {
            if (!TryBuildRoutineDefinition(out var definition))
                return false;

            if (_routineRunner.State is RoutineRunState.RunningStep or RoutineRunState.AwaitingAdvance)
                _routineRunner.Stop();

            _routineRunner.Load(definition);
            _routineRunner.Start();
            RefreshRoutineDisplay();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    private void RefreshRoutineDisplay()
    {
        var awaiting = _routineRunner.State == RoutineRunState.AwaitingAdvance;
        RoutineAdvanceButton.Visibility = awaiting ? Visibility.Visible : Visibility.Collapsed;
        RoutineAdvanceButton.IsEnabled = awaiting;

        if (_routineRunner.CurrentStep is { } step)
        {
            // Índice 1-based na UI
            RoutineStepDisplay.Text = $"Passo {_routineRunner.CurrentStepIndex + 1}: {step.Name}";
        }
        else
        {
            RoutineStepDisplay.Text = "Passo: —";
        }

        RoutineRemainingDisplay.Text = ElapsedTime.ToDisplayString(_routineRunner.RemainingInCurrentStep);
        RoutineStateDisplay.Text = $"Estado: {_routineRunner.State}";
        SyncRoutineAdvanceHotkeyRegistration();
    }

    private void SyncRoutineAdvanceHotkeyRegistration()
    {
        var shouldRegister = _routineRunner.State is RoutineRunState.RunningStep or RoutineRunState.AwaitingAdvance;
        if (shouldRegister)
            RegisterRoutineAdvanceHotkey();
        else
            UnregisterRoutineAdvanceHotkey();
    }

    private void RegisterRoutineAdvanceHotkey()
    {
        if (_routineAdvanceHotkeyRegistered)
            return;

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
            return;

        if (RegisterHotKey(hwnd, RoutineAdvanceHotkeyId, ModNoRepeat, VkF8))
            _routineAdvanceHotkeyRegistered = true;
    }

    private void UnregisterRoutineAdvanceHotkey()
    {
        if (!_routineAdvanceHotkeyRegistered)
            return;

        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
            _ = UnregisterHotKey(hwnd, RoutineAdvanceHotkeyId);

        _routineAdvanceHotkeyRegistered = false;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    // --- ADHD ---

    private void AdhdRefreshWindows_Click(object sender, RoutedEventArgs e) => RefreshAdhdWindowList();

    private void AdhdWindowList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AdhdWindowList.SelectedItem is OpenWindowInfo info)
            AdhdFocusWindowId.Text = info.WindowId;
    }

    private void RefreshAdhdWindowList()
    {
        try
        {
            var selectedId = (AdhdWindowList.SelectedItem as OpenWindowInfo)?.WindowId
                             ?? AdhdFocusWindowId.Text?.Trim();

            var windows = _openWindowEnumerator.ListOpenWindows();
            _adhdWindows.Clear();
            foreach (var window in windows)
                _adhdWindows.Add(window);

            if (!string.IsNullOrWhiteSpace(selectedId))
            {
                var match = _adhdWindows.FirstOrDefault(w =>
                    string.Equals(w.WindowId, selectedId, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                {
                    AdhdWindowList.SelectedItem = match;
                    AdhdFocusWindowId.Text = match.WindowId;
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "ADHD", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void AdhdCaptureFocus_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var id = _focusMonitor.GetFocusedWindowId();
            if (string.IsNullOrWhiteSpace(id))
            {
                MessageBox.Show("Não foi possível obter a janela em foco.", "ADHD", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            AdhdFocusWindowId.Text = id;
            var match = _adhdWindows.FirstOrDefault(w =>
                string.Equals(w.WindowId, id, StringComparison.OrdinalIgnoreCase)
                || string.Equals(w.ProcessName, WindowIdFormatter.GetProcessName(id), StringComparison.OrdinalIgnoreCase));
            if (match is not null)
                AdhdWindowList.SelectedItem = match;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "ADHD", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void AdhdStart_Click(object sender, RoutedEventArgs e) => StartAdhdFromInputs();

    private bool StartAdhdFromInputs()
    {
        if (!TryParsePositiveInt(AdhdAwaySeconds.Text, "Limite de ausência (s)", out var seconds))
            return false;

        var windowId = (AdhdWindowList.SelectedItem as OpenWindowInfo)?.WindowId
                       ?? AdhdFocusWindowId.Text?.Trim()
                       ?? string.Empty;
        if (string.IsNullOrWhiteSpace(windowId))
        {
            MessageBox.Show(
                "Selecione uma aplicação/janela na lista (ou atualize e escolha) antes de iniciar.",
                "ADHD",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }

        try
        {
            _adhdSession.Start(windowId, TimeSpan.FromSeconds(seconds));
            AdhdFocusWindowId.Text = windowId;
            RefreshAdhdDisplay();
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "ADHD", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }
    }

    private void AdhdStop_Click(object sender, RoutedEventArgs e)
    {
        _adhdSession.Stop();
        RefreshAdhdDisplay();
    }

    private void OnAdhdNotify(string focusWindowId, TimeSpan awayDuration)
    {
        var text = $"Volte para '{focusWindowId}' (ausência {ElapsedTime.ToDisplayString(awayDuration)})";
        Dispatcher.BeginInvoke(() =>
        {
            _adhdLastNotification = text;
            AdhdLastNotifyDisplay.Text = $"Última notificação: {text}";
            _trayIcon?.ShowBalloonTip(
                4000,
                "ADHD — volte ao foco",
                text,
                WinForms.ToolTipIcon.Info);
        });
    }

    private void RefreshAdhdDisplay()
    {
        AdhdActiveDisplay.Text = _adhdSession.IsActive ? "Ativo: sim" : "Ativo: não";
        AdhdAwayDisplay.Text = $"Ausência: {ElapsedTime.ToDisplayString(_adhdSession.CurrentAwayDuration)}";
        var limit = _adhdSession.IsActive ? _adhdSession.AwayLimit : ParseAdhdLimitOrDefault();
        AdhdLimitDisplay.Text = $"Limite: {ElapsedTime.ToDisplayString(limit)}";
        AdhdLastNotifyDisplay.Text = $"Última notificação: {_adhdLastNotification}";
    }

    private TimeSpan ParseAdhdLimitOrDefault()
    {
        if (int.TryParse(AdhdAwaySeconds.Text?.Trim(), out var seconds) && seconds > 0)
            return TimeSpan.FromSeconds(seconds);
        return TimeSpan.FromSeconds(30);
    }

    // --- Presets ---
    // OptionsJson schemas (System.Text.Json, camelCase):
    // Countdown: { "hours":0, "minutes":1, "seconds":0 }
    // Pomodoro:  { "focusMinutes":25, "breakMinutes":5, "autoAdvance":true }
    // Alarm:     { "time":"07:00", "volume":70 }
    // Routine:   { "name":"...", "steps":[{"name":"...","minutes":2,"seconds":0}] }
    // Adhd:      { "awaySeconds":30, "windowId":"process:title" }

    private void PresetFeatureType_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded)
            return;
        _ = RefreshPresetListAsync();
    }

    private void PresetRefresh_Click(object sender, RoutedEventArgs e) => _ = RefreshPresetListAsync();

    private async Task RefreshPresetListAsync()
    {
        try
        {
            if (!TryGetSelectedPresetFeatureType(out var featureType))
                return;

            var list = await _configRepository.ListByTypeAsync(featureType);
            PresetList.ItemsSource = list.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void PresetSave_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!TryGetSelectedPresetFeatureType(out var featureType))
                return;

            var name = PresetName.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Informe o nome do preset.", "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TrySnapshotOptionsJson(featureType, out var optionsJson))
                return;

            await _configRepository.AddAsync(new SavedConfig(name, featureType, optionsJson));
            await RefreshPresetListAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void PresetDelete_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (PresetList.SelectedItem is not SavedConfig selected)
            {
                MessageBox.Show("Selecione um preset na lista.", "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            await _configRepository.DeleteAsync(selected.Id);
            await RefreshPresetListAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void PresetRun_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (PresetList.SelectedItem is not SavedConfig selected)
            {
                MessageBox.Show("Selecione um preset na lista.", "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ApplyPresetAndStart(selected);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ApplyPresetAndStart(SavedConfig preset)
    {
        switch (preset.FeatureType)
        {
            case FeatureType.Countdown:
            {
                var dto = JsonSerializer.Deserialize<CountdownPresetDto>(preset.OptionsJson, PresetJsonOptions)
                    ?? throw new InvalidOperationException("OptionsJson de Contagem inválido.");
                CountdownHours.Text = dto.Hours.ToString();
                CountdownMinutes.Text = dto.Minutes.ToString();
                CountdownSeconds.Text = dto.Seconds.ToString();
                MainTabs.SelectedItem = TabCountdown;
                StartCountdownFromInputs();
                break;
            }
            case FeatureType.Pomodoro:
            {
                var dto = JsonSerializer.Deserialize<PomodoroPresetDto>(preset.OptionsJson, PresetJsonOptions)
                    ?? throw new InvalidOperationException("OptionsJson de Pomodoro inválido.");
                PomodoroFocusMinutes.Text = dto.FocusMinutes.ToString();
                PomodoroBreakMinutes.Text = dto.BreakMinutes.ToString();
                PomodoroAutoAdvance.IsChecked = dto.AutoAdvance;
                MainTabs.SelectedItem = TabPomodoro;
                StartPomodoroFromInputs();
                break;
            }
            case FeatureType.Alarm:
            {
                var dto = JsonSerializer.Deserialize<AlarmPresetDto>(preset.OptionsJson, PresetJsonOptions)
                    ?? throw new InvalidOperationException("OptionsJson de Alarme inválido.");
                AlarmTargetTime.Text = dto.Time;
                AlarmVolume.Text = dto.Volume.ToString();
                MainTabs.SelectedItem = TabAlarm;
                ScheduleAlarmFromInputs();
                break;
            }
            case FeatureType.Routine:
            {
                var dto = JsonSerializer.Deserialize<RoutinePresetDto>(preset.OptionsJson, PresetJsonOptions)
                    ?? throw new InvalidOperationException("OptionsJson de Rotina inválido.");
                var steps = (dto.Steps ?? [])
                    .Select(s => new RoutineStepItem(s.Name, s.Minutes, s.Seconds));
                ApplyRoutineStepsToUi(dto.Name ?? preset.Name, steps);
                MainTabs.SelectedItem = TabRoutine;
                LoadRoutineFromUiAndStart();
                break;
            }
            case FeatureType.Adhd:
            {
                var dto = JsonSerializer.Deserialize<AdhdPresetDto>(preset.OptionsJson, PresetJsonOptions)
                    ?? throw new InvalidOperationException("OptionsJson de ADHD inválido.");
                AdhdAwaySeconds.Text = dto.AwaySeconds.ToString();
                AdhdFocusWindowId.Text = dto.WindowId ?? string.Empty;
                RefreshAdhdWindowList();
                MainTabs.SelectedItem = TabAdhd;
                StartAdhdFromInputs();
                break;
            }
            default:
                MessageBox.Show($"Tipo {preset.FeatureType} não suportado nesta aba.", "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
                break;
        }
    }

    private bool TrySnapshotOptionsJson(FeatureType featureType, out string optionsJson)
    {
        optionsJson = "{}";
        return featureType switch
        {
            FeatureType.Countdown => TrySnapshotCountdownJson(out optionsJson),
            FeatureType.Pomodoro => TrySnapshotPomodoroJson(out optionsJson),
            FeatureType.Alarm => TrySnapshotAlarmJson(out optionsJson),
            FeatureType.Routine => TrySnapshotRoutineJson(out optionsJson),
            FeatureType.Adhd => TrySnapshotAdhdJson(out optionsJson),
            _ => FailPreset($"Tipo {featureType} não suportado para salvar.", out optionsJson)
        };
    }

    private bool TrySnapshotCountdownJson(out string optionsJson)
    {
        optionsJson = "{}";
        if (!TryParseNonNegativeInt(CountdownHours.Text, "Horas", out var hours) ||
            !TryParseNonNegativeInt(CountdownMinutes.Text, "Minutos", out var minutes) ||
            !TryParseNonNegativeInt(CountdownSeconds.Text, "Segundos", out var seconds))
            return false;

        optionsJson = JsonSerializer.Serialize(new CountdownPresetDto(hours, minutes, seconds), PresetJsonOptions);
        return true;
    }

    private bool TrySnapshotPomodoroJson(out string optionsJson)
    {
        optionsJson = "{}";
        if (!TryParsePositiveInt(PomodoroFocusMinutes.Text, "Foco (min)", out var focus) ||
            !TryParsePositiveInt(PomodoroBreakMinutes.Text, "Pausa (min)", out var brk))
            return false;

        optionsJson = JsonSerializer.Serialize(
            new PomodoroPresetDto(focus, brk, PomodoroAutoAdvance.IsChecked == true),
            PresetJsonOptions);
        return true;
    }

    private bool TrySnapshotAlarmJson(out string optionsJson)
    {
        optionsJson = "{}";
        if (!TimeOnly.TryParse(AlarmTargetTime.Text, out _))
        {
            MessageBox.Show("Horário do Alarme inválido.", "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!TryParseNonNegativeInt(AlarmVolume.Text, "Volume", out var volume))
            return false;

        if (volume > 100)
        {
            MessageBox.Show("Volume deve ser um inteiro entre 0 e 100.", "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        optionsJson = JsonSerializer.Serialize(
            new AlarmPresetDto(AlarmTargetTime.Text.Trim(), volume),
            PresetJsonOptions);
        return true;
    }

    private bool TrySnapshotRoutineJson(out string optionsJson)
    {
        optionsJson = "{}";
        var name = RoutineName.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Nome da rotina vazio.", "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (_routineSteps.Count == 0)
        {
            MessageBox.Show("Rotina sem passos.", "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        var dto = new RoutinePresetDto(
            name,
            _routineSteps.Select(s => new RoutineStepPresetDto(s.Name, s.Minutes, s.Seconds)).ToList());
        optionsJson = JsonSerializer.Serialize(dto, PresetJsonOptions);
        return true;
    }

    private bool TrySnapshotAdhdJson(out string optionsJson)
    {
        optionsJson = "{}";
        if (!TryParsePositiveInt(AdhdAwaySeconds.Text, "Limite de ausência (s)", out var awaySeconds))
            return false;

        var windowId = (AdhdWindowList.SelectedItem as OpenWindowInfo)?.WindowId
                       ?? AdhdFocusWindowId.Text?.Trim()
                       ?? string.Empty;
        if (string.IsNullOrWhiteSpace(windowId))
        {
            MessageBox.Show(
                "Selecione uma aplicação/janela na lista (ou informe o WindowId) antes de salvar.",
                "Presets",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }

        optionsJson = JsonSerializer.Serialize(new AdhdPresetDto(awaySeconds, windowId), PresetJsonOptions);
        return true;
    }

    private static bool FailPreset(string message, out string optionsJson)
    {
        optionsJson = "{}";
        MessageBox.Show(message, "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
        return false;
    }

    private bool TryGetSelectedPresetFeatureType(out FeatureType featureType)
    {
        featureType = FeatureType.Countdown;
        if (PresetFeatureType.SelectedItem is not ComboBoxItem item || item.Tag is not string tag)
        {
            MessageBox.Show("Selecione um tipo de preset.", "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!Enum.TryParse(tag, ignoreCase: true, out featureType))
        {
            MessageBox.Show($"Tipo inválido: {tag}", "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        return true;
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

    private sealed class RoutineStepItem
    {
        public RoutineStepItem(string name, int minutes, int seconds)
        {
            Name = name;
            Minutes = minutes;
            Seconds = seconds;
        }

        public string Name { get; }
        public int Minutes { get; }
        public int Seconds { get; }
        public string Display => $"{Name} — {Minutes:00}:{Seconds:00}";
    }

    private sealed record CountdownPresetDto(int Hours, int Minutes, int Seconds);
    private sealed record PomodoroPresetDto(int FocusMinutes, int BreakMinutes, bool AutoAdvance);
    private sealed record AlarmPresetDto(string Time, int Volume);
    private sealed record RoutinePresetDto(string Name, List<RoutineStepPresetDto> Steps);
    private sealed record RoutineStepPresetDto(string Name, int Minutes, int Seconds);
    private sealed record AdhdPresetDto(int AwaySeconds, string WindowId);
}
