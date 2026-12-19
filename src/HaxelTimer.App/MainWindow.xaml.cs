using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using HaxelTimer.App.Dwm;
using HaxelTimer.App.Hotkeys;
using HaxelTimer.App.Presets;
using HaxelTimer.Core.Assets;
using HaxelTimer.Core.Audio;
using HaxelTimer.Core.Common;
using HaxelTimer.Core.Configs;
using HaxelTimer.Core.Focus;
using HaxelTimer.Core.Hotkeys;
using HaxelTimer.Core.Navigation;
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
    public static readonly DependencyProperty NavExpandedProperty =
        DependencyProperty.Register(
            nameof(NavExpanded),
            typeof(bool),
            typeof(MainWindow),
            new PropertyMetadata(true));

    public bool NavExpanded
    {
        get => (bool)GetValue(NavExpandedProperty);
        set => SetValue(NavExpandedProperty, value);
    }

    private const int RoutineAdvanceHotkeyId = 0x4838; // 'H8'
    private const int ModNoRepeat = 0x4000;
    private const int WmHotkey = 0x0312;
    private bool _navSelecting;

    private static readonly JsonSerializerOptions PresetJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly SystemClock _clock = new();
    private readonly ISoundPlayer _soundPlayer = new MediaSoundPlayer();
    private readonly IConfigRepository _configRepository = new JsonConfigRepository(JsonConfigRepository.DefaultFilePath);
    private readonly JsonHotkeySettingsStore _hotkeySettingsStore =
        new(JsonHotkeySettingsStore.DefaultFilePath);
    private HotkeySettings _hotkeySettings = HotkeySettings.Defaults;
    private Key _routineAdvanceKey = Key.F8;
    private Key _stopwatchToggleKey = Key.F9;
    private readonly StopwatchSession _stopwatch;
    private readonly RoutineRunner _routineRunner;
    private readonly Win32FocusMonitor _focusMonitor = new();
    private readonly IOpenWindowEnumerator _openWindowEnumerator = new Win32OpenWindowEnumerator();
    private readonly AdhdFocusSession _adhdSession;
    private readonly ObservableCollection<RoutineStepItem> _routineSteps = new();
    private readonly ObservableCollection<OpenWindowInfo> _adhdWindows = new();
    private readonly ObservableCollection<string> _adhdAllowedIds = new();

    private readonly ObservableCollection<PresetCardVm> _countdownCards = new();
    private readonly ObservableCollection<PresetCardVm> _pomodoroCards = new();
    private readonly ObservableCollection<PresetCardVm> _alarmCards = new();
    private readonly ObservableCollection<PresetCardVm> _routineCards = new();
    private readonly ObservableCollection<PresetCardVm> _adhdCards = new();

    private Guid? _countdownEditingId;
    private Guid? _pomodoroEditingId;
    private Guid? _alarmEditingId;
    private Guid? _routineEditingId;
    private Guid? _adhdEditingId;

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
        AdhdAllowedList.ItemsSource = _adhdAllowedIds;
        CountdownCards.ItemsSource = _countdownCards;
        PomodoroCards.ItemsSource = _pomodoroCards;
        AlarmCards.ItemsSource = _alarmCards;
        RoutineCards.ItemsSource = _routineCards;
        AdhdCards.ItemsSource = _adhdCards;

        NavPrimaryList.ItemsSource = AppNavigationCatalog.PrimaryItems;
        NavFooterList.ItemsSource = AppNavigationCatalog.FooterItems;
        NavExpanded = true;

        ApplyHotkeySettings(_hotkeySettingsStore.Load());

        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _uiTimer.Tick += (_, _) => OnUiTick();
        _uiTimer.Start();
        RefreshAllDisplays();
        RefreshAdhdWindowList();
        _ = RefreshAllCardCollectionsAsync();
        NavigateTo(AppSection.Stopwatch, selectInList: true);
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
            Icon = LoadTrayIcon(),
            Visible = true,
            ContextMenuStrip = menu
        };
        _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(RestoreFromTray);
    }

    private static System.Drawing.Icon LoadTrayIcon()
    {
        var iconPath = AppIconPaths.ResolveRelativeToBase(AppContext.BaseDirectory);
        if (File.Exists(iconPath))
        {
            try
            {
                return new System.Drawing.Icon(iconPath);
            }
            catch
            {
                // fall through to default
            }
        }

        return System.Drawing.SystemIcons.Application;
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
        RefreshWallClockDisplay();
        RefreshStopwatchDisplay();
        RefreshCountdownDisplay();
        RefreshPomodoroDisplay();
        RefreshAlarmDisplay();
        RefreshRoutineDisplay();
        RefreshAdhdDisplay();
    }

    private void RefreshWallClockDisplay()
    {
        var now = _clock.LocalNow;
        WallClockDisplay.Text = WallClockFormatter.Format(now);
        WallDateDisplay.Text = WallClockFormatter.FormatDate(now);
    }

    private async void NavList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_navSelecting || !IsLoaded)
            return;

        if (sender is not ListBox list || list.SelectedItem is not AppNavItem item)
            return;

        _navSelecting = true;
        try
        {
            if (ReferenceEquals(list, NavPrimaryList))
                NavFooterList.SelectedItem = null;
            else
                NavPrimaryList.SelectedItem = null;

            await NavigateToAsync(item.Section, selectInList: false);
        }
        finally
        {
            _navSelecting = false;
        }
    }

    private void NavToggle_Click(object sender, RoutedEventArgs e)
    {
        NavExpanded = !NavExpanded;
        NavColumn.Width = new GridLength(NavExpanded ? 220 : 80);
    }

    private void NavigateTo(AppSection section, bool selectInList) =>
        _ = NavigateToAsync(section, selectInList);

    private async Task NavigateToAsync(AppSection section, bool selectInList)
    {
        PageStopwatch.Visibility = section == AppSection.Stopwatch ? Visibility.Visible : Visibility.Collapsed;
        PageCountdown.Visibility = section == AppSection.Countdown ? Visibility.Visible : Visibility.Collapsed;
        PagePomodoro.Visibility = section == AppSection.Pomodoro ? Visibility.Visible : Visibility.Collapsed;
        PageAlarm.Visibility = section == AppSection.Alarm ? Visibility.Visible : Visibility.Collapsed;
        PageRoutine.Visibility = section == AppSection.Routine ? Visibility.Visible : Visibility.Collapsed;
        PageAdhd.Visibility = section == AppSection.Adhd ? Visibility.Visible : Visibility.Collapsed;
        PageSettings.Visibility = section == AppSection.Settings ? Visibility.Visible : Visibility.Collapsed;

        var nav = AppNavigationCatalog.Find(section);
        PageTitleText.Text = nav?.Title ?? section.ToString();
        PageSubtitleText.Text = section == AppSection.Settings
            ? "Preferências"
            : "HaxelTimer";

        if (selectInList && nav is not null)
        {
            _navSelecting = true;
            try
            {
                if (AppNavigationCatalog.PrimaryItems.Any(i => i.Section == section))
                {
                    NavPrimaryList.SelectedItem = nav;
                    NavFooterList.SelectedItem = null;
                }
                else
                {
                    NavFooterList.SelectedItem = nav;
                    NavPrimaryList.SelectedItem = null;
                }
            }
            finally
            {
                _navSelecting = false;
            }
        }

        await RefreshCardsForSectionAsync(section);
    }

    private async Task RefreshAllCardCollectionsAsync()
    {
        await RefreshCardsAsync(FeatureType.Countdown, _countdownCards, CountdownEmpty);
        await RefreshCardsAsync(FeatureType.Pomodoro, _pomodoroCards, PomodoroEmpty);
        await RefreshCardsAsync(FeatureType.Alarm, _alarmCards, AlarmEmpty);
        await RefreshCardsAsync(FeatureType.Routine, _routineCards, RoutineEmpty);
        await RefreshCardsAsync(FeatureType.Adhd, _adhdCards, AdhdEmpty);
    }

    private Task RefreshCardsForSectionAsync(AppSection section) =>
        section switch
        {
            AppSection.Countdown => RefreshCardsAsync(FeatureType.Countdown, _countdownCards, CountdownEmpty),
            AppSection.Pomodoro => RefreshCardsAsync(FeatureType.Pomodoro, _pomodoroCards, PomodoroEmpty),
            AppSection.Alarm => RefreshCardsAsync(FeatureType.Alarm, _alarmCards, AlarmEmpty),
            AppSection.Routine => RefreshCardsAsync(FeatureType.Routine, _routineCards, RoutineEmpty),
            AppSection.Adhd => RefreshCardsAsync(FeatureType.Adhd, _adhdCards, AdhdEmpty),
            _ => Task.CompletedTask
        };

    private async Task RefreshCardsAsync(
        FeatureType featureType,
        ObservableCollection<PresetCardVm> target,
        TextBlock emptyLabel)
    {
        try
        {
            var list = await _configRepository.ListByTypeAsync(featureType);
            target.Clear();
            foreach (var cfg in list.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase))
            {
                target.Add(new PresetCardVm
                {
                    Id = cfg.Id,
                    Name = cfg.Name,
                    Summary = PresetSummaryFormatter.Format(cfg),
                    Config = cfg
                });
            }

            emptyLabel.Visibility = target.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Presets", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static void ShowList(FrameworkElement listPane, FrameworkElement editorPane)
    {
        editorPane.BeginAnimation(UIElement.OpacityProperty, null);
        editorPane.Visibility = Visibility.Collapsed;
        AnimatePaneIn(listPane);
    }

    private static void ShowEditor(FrameworkElement listPane, FrameworkElement editorPane)
    {
        listPane.BeginAnimation(UIElement.OpacityProperty, null);
        listPane.Visibility = Visibility.Collapsed;
        AnimatePaneIn(editorPane);
    }

    private static void AnimatePaneIn(FrameworkElement pane)
    {
        pane.Opacity = 0;
        if (pane.RenderTransform is not TranslateTransform)
            pane.RenderTransform = new TranslateTransform();

        var transform = (TranslateTransform)pane.RenderTransform;
        transform.Y = 14;
        pane.Visibility = Visibility.Visible;

        var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease };
        var slide = new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease };
        pane.BeginAnimation(UIElement.OpacityProperty, fade);
        transform.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    private static PresetCardVm? CardFromSender(object sender) =>
        (sender as FrameworkElement)?.Tag as PresetCardVm;

    // --- Cronômetro ---

    private void StopwatchToggle_Click(object sender, RoutedEventArgs e) =>
        ApplyStopwatchAction(PlayPauseToggle.Resolve(_stopwatch.State, canStartFromIdle: true));

    private bool ApplyStopwatchAction(PlayPauseAction action)
    {
        switch (action)
        {
            case PlayPauseAction.Start:
                _stopwatch.Start();
                break;
            case PlayPauseAction.Pause:
                _stopwatch.Pause();
                break;
            case PlayPauseAction.Resume:
                _stopwatch.Resume();
                break;
            default:
                return false;
        }

        RefreshStopwatchDisplay();
        return true;
    }

    private void StopwatchReset_Click(object sender, RoutedEventArgs e)
    {
        _stopwatch.Reset();
        RefreshStopwatchDisplay();
    }

    private void RefreshStopwatchDisplay()
    {
        StopwatchDisplay.Text = ElapsedTime.ToDisplayString(_stopwatch.Elapsed);
        ApplyPlayPauseView(
            StopwatchToggleButton,
            StopwatchToggleGlyph,
            PlayPauseToggle.Describe(_stopwatch.State, canStartFromIdle: true));
    }

    private static void ApplyPlayPauseView(Button button, TextBlock glyph, PlayPauseView view)
    {
        glyph.Text = view.Glyph;
        button.ToolTip = view.ToolTip;
        button.IsEnabled = view.IsEnabled;
    }

    // --- Contagem ---

    private void CountdownAdd_Click(object sender, RoutedEventArgs e)
    {
        _countdownEditingId = null;
        CountdownName.Text = string.Empty;
        CountdownHours.Text = "0";
        CountdownMinutes.Text = "1";
        CountdownSeconds.Text = "0";
        ShowEditor(CountdownListPane, CountdownEditorPane);
    }

    private void CountdownEdit_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;

        try
        {
            var dto = JsonSerializer.Deserialize<CountdownPresetDto>(card.Config.OptionsJson, PresetJsonOptions)
                ?? throw new InvalidOperationException("OptionsJson de Contagem inválido.");
            _countdownEditingId = card.Id;
            CountdownName.Text = card.Name;
            CountdownHours.Text = dto.Hours.ToString();
            CountdownMinutes.Text = dto.Minutes.ToString();
            CountdownSeconds.Text = dto.Seconds.ToString();
            ShowEditor(CountdownListPane, CountdownEditorPane);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Contagem", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void CountdownSave_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var name = CountdownName.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Informe o nome.", "Contagem", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TrySnapshotCountdownJson(out var optionsJson))
                return;

            await PersistPresetAsync(FeatureType.Countdown, name, optionsJson, _countdownEditingId);
            ShowList(CountdownListPane, CountdownEditorPane);
            await RefreshCardsAsync(FeatureType.Countdown, _countdownCards, CountdownEmpty);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Contagem", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void CountdownEditorCancel_Click(object sender, RoutedEventArgs e)
    {
        ShowList(CountdownListPane, CountdownEditorPane);
        await RefreshCardsAsync(FeatureType.Countdown, _countdownCards, CountdownEmpty);
    }

    private void CountdownPlay_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;
        ApplyPresetAndStart(card.Config);
    }

    private async void CountdownDelete_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;
        await DeletePresetAsync(card, FeatureType.Countdown, _countdownCards, CountdownEmpty, "Contagem");
    }

    private void CountdownToggle_Click(object sender, RoutedEventArgs e)
    {
        switch (PlayPauseToggle.Resolve(_countdown?.State, canStartFromIdle: false))
        {
            case PlayPauseAction.Pause:
                _countdown?.Pause();
                break;
            case PlayPauseAction.Resume:
                _countdown?.Resume();
                break;
        }

        RefreshCountdownDisplay();
    }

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
        ApplyPlayPauseView(
            CountdownToggleButton,
            CountdownToggleGlyph,
            PlayPauseToggle.Describe(_countdown?.State, canStartFromIdle: false));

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

    private void PomodoroAdd_Click(object sender, RoutedEventArgs e)
    {
        _pomodoroEditingId = null;
        PomodoroName.Text = string.Empty;
        PomodoroFocusMinutes.Text = "25";
        PomodoroBreakMinutes.Text = "5";
        PomodoroLongBreakMinutes.Text = "15";
        PomodoroLongBreakEvery.Text = "4";
        PomodoroAutoAdvance.IsChecked = true;
        ShowEditor(PomodoroListPane, PomodoroEditorPane);
    }

    private void PomodoroEdit_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;

        try
        {
            var dto = JsonSerializer.Deserialize<PomodoroPresetDto>(card.Config.OptionsJson, PresetJsonOptions)
                ?? throw new InvalidOperationException("OptionsJson de Pomodoro inválido.");
            _pomodoroEditingId = card.Id;
            PomodoroName.Text = card.Name;
            PomodoroFocusMinutes.Text = dto.FocusMinutes.ToString();
            PomodoroBreakMinutes.Text = dto.BreakMinutes.ToString();
            PomodoroLongBreakMinutes.Text = (dto.LongBreakMinutes ?? 15).ToString();
            PomodoroLongBreakEvery.Text = (dto.LongBreakEvery ?? 4).ToString();
            PomodoroAutoAdvance.IsChecked = dto.AutoAdvance;
            ShowEditor(PomodoroListPane, PomodoroEditorPane);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Pomodoro", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void PomodoroSave_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var name = PomodoroName.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Informe o nome.", "Pomodoro", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TrySnapshotPomodoroJson(out var optionsJson))
                return;

            await PersistPresetAsync(FeatureType.Pomodoro, name, optionsJson, _pomodoroEditingId);
            ShowList(PomodoroListPane, PomodoroEditorPane);
            await RefreshCardsAsync(FeatureType.Pomodoro, _pomodoroCards, PomodoroEmpty);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Pomodoro", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void PomodoroEditorCancel_Click(object sender, RoutedEventArgs e)
    {
        ShowList(PomodoroListPane, PomodoroEditorPane);
        await RefreshCardsAsync(FeatureType.Pomodoro, _pomodoroCards, PomodoroEmpty);
    }

    private void PomodoroPlay_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;
        ApplyPresetAndStart(card.Config);
    }

    private async void PomodoroDelete_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;
        await DeletePresetAsync(card, FeatureType.Pomodoro, _pomodoroCards, PomodoroEmpty, "Pomodoro");
    }

    private void PomodoroToggle_Click(object sender, RoutedEventArgs e)
    {
        switch (PlayPauseToggle.Resolve(_pomodoro?.State, canStartFromIdle: false))
        {
            case PlayPauseAction.Pause:
                _pomodoro?.Pause();
                break;
            case PlayPauseAction.Resume:
                _pomodoro?.Resume();
                break;
        }

        RefreshPomodoroDisplay();
    }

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
            !TryParsePositiveInt(PomodoroBreakMinutes.Text, "Pausa (min)", out var breakMinutes) ||
            !TryParsePositiveInt(PomodoroLongBreakMinutes.Text, "Pausa longa (min)", out var longBreakMinutes) ||
            !TryParsePositiveInt(PomodoroLongBreakEvery.Text, "A cada N focos", out var longBreakEvery))
            return false;

        try
        {
            var config = new PomodoroConfig(
                focusMinutes,
                breakMinutes,
                longBreakMinutes,
                longBreakEvery,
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
        ApplyPlayPauseView(
            PomodoroToggleButton,
            PomodoroToggleGlyph,
            PlayPauseToggle.Describe(_pomodoro?.State, canStartFromIdle: false));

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

    private void AlarmAdd_Click(object sender, RoutedEventArgs e)
    {
        _alarmEditingId = null;
        AlarmName.Text = string.Empty;
        AlarmTargetTime.Text = "07:00";
        AlarmVolume.Text = "70";
        ShowEditor(AlarmListPane, AlarmEditorPane);
    }

    private void AlarmEdit_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;

        try
        {
            var dto = JsonSerializer.Deserialize<AlarmPresetDto>(card.Config.OptionsJson, PresetJsonOptions)
                ?? throw new InvalidOperationException("OptionsJson de Alarme inválido.");
            _alarmEditingId = card.Id;
            AlarmName.Text = card.Name;
            AlarmTargetTime.Text = dto.Time;
            AlarmVolume.Text = dto.Volume.ToString();
            ShowEditor(AlarmListPane, AlarmEditorPane);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void AlarmSave_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var name = AlarmName.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Informe o nome.", "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TrySnapshotAlarmJson(out var optionsJson))
                return;

            await PersistPresetAsync(FeatureType.Alarm, name, optionsJson, _alarmEditingId);
            ShowList(AlarmListPane, AlarmEditorPane);
            await RefreshCardsAsync(FeatureType.Alarm, _alarmCards, AlarmEmpty);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void AlarmEditorCancel_Click(object sender, RoutedEventArgs e)
    {
        ShowList(AlarmListPane, AlarmEditorPane);
        await RefreshCardsAsync(FeatureType.Alarm, _alarmCards, AlarmEmpty);
    }

    private void AlarmPlay_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;
        ApplyPresetAndStart(card.Config);
    }

    private async void AlarmDelete_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;
        await DeletePresetAsync(card, FeatureType.Alarm, _alarmCards, AlarmEmpty, "Alarme");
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

    private void RoutineAdd_Click(object sender, RoutedEventArgs e)
    {
        _routineEditingId = null;
        RoutineName.Text = "Minha rotina";
        _routineSteps.Clear();
        RoutineStepName.Text = "Aquecimento";
        RoutineStepMinutes.Text = "1";
        RoutineStepSeconds.Text = "0";
        RoutineStepRepeat.Text = "1";
        ShowEditor(RoutineListPane, RoutineEditorPane);
    }

    private void RoutineEdit_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;

        try
        {
            var dto = JsonSerializer.Deserialize<RoutinePresetDto>(card.Config.OptionsJson, PresetJsonOptions)
                ?? throw new InvalidOperationException("OptionsJson de Rotina inválido.");
            _routineEditingId = card.Id;
            var steps = (dto.Steps ?? [])
                .Select(s => new RoutineStepItem(s.Name, s.Minutes, s.Seconds, RoutineExpansion.EffectiveRepeat(s.Repeat)));
            ApplyRoutineStepsToUi(dto.Name ?? card.Name, steps);
            ShowEditor(RoutineListPane, RoutineEditorPane);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void RoutineSave_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var name = RoutineName.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Informe o nome da rotina.", "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TrySnapshotRoutineJson(out var optionsJson))
                return;

            await PersistPresetAsync(FeatureType.Routine, name, optionsJson, _routineEditingId);
            ShowList(RoutineListPane, RoutineEditorPane);
            await RefreshCardsAsync(FeatureType.Routine, _routineCards, RoutineEmpty);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void RoutineEditorCancel_Click(object sender, RoutedEventArgs e)
    {
        ShowList(RoutineListPane, RoutineEditorPane);
        await RefreshCardsAsync(FeatureType.Routine, _routineCards, RoutineEmpty);
    }

    private void RoutinePlay_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;
        ApplyPresetAndStart(card.Config);
    }

    private async void RoutineDelete_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;
        await DeletePresetAsync(card, FeatureType.Routine, _routineCards, RoutineEmpty, "Rotina");
    }

    private void RoutineAddStep_Click(object sender, RoutedEventArgs e)
    {
        var name = RoutineStepName.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            MessageBox.Show("Informe o nome do passo.", "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseNonNegativeInt(RoutineStepMinutes.Text, "Minutos do passo", out var minutes) ||
            !TryParseNonNegativeInt(RoutineStepSeconds.Text, "Segundos do passo", out var seconds) ||
            !TryParsePositiveInt(RoutineStepRepeat.Text, "Repetições", out var repeat))
            return;

        var duration = TimeSpan.FromMinutes(minutes) + TimeSpan.FromSeconds(seconds);
        if (duration <= TimeSpan.Zero)
        {
            MessageBox.Show("A duração do passo deve ser maior que zero.", "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _routineSteps.Add(new RoutineStepItem(name, minutes, seconds, repeat));
    }

    private void RoutineRemoveStep_Click(object sender, RoutedEventArgs e)
    {
        if (RoutineStepsList.SelectedItem is RoutineStepItem selected)
            _routineSteps.Remove(selected);
    }

    private void RoutineStop_Click(object sender, RoutedEventArgs e)
    {
        _routineRunner.Stop();
        RefreshRoutineDisplay();
    }

    private void RoutineAdvance_Click(object sender, RoutedEventArgs e) => TryRoutineAdvance();

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == _routineAdvanceKey)
        {
            if (TryRoutineAdvance())
                e.Handled = true;
            return;
        }

        if (e.Key == _stopwatchToggleKey)
        {
            if (TryToggleStopwatchPauseResume())
                e.Handled = true;
        }
    }

    private void SettingsSaveHotkeys_Click(object sender, RoutedEventArgs e)
    {
        var advanceText = SettingsAdvanceKey.Text?.Trim() ?? string.Empty;
        var stopwatchText = SettingsStopwatchKey.Text?.Trim() ?? string.Empty;

        if (!TryParseHotkey(advanceText, out var advanceKey))
        {
            MessageBox.Show(
                $"Tecla de Prosseguir inválida: '{advanceText}'. Use ex.: F8.",
                "Ajustes",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (!TryParseHotkey(stopwatchText, out var stopwatchKey))
        {
            MessageBox.Show(
                $"Tecla de Cronômetro inválida: '{stopwatchText}'. Use ex.: F9.",
                "Ajustes",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (advanceKey == stopwatchKey)
        {
            MessageBox.Show(
                "As duas ações precisam de teclas diferentes.",
                "Ajustes",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (VirtualKeyMap.FromWpfKey(advanceKey) is null)
        {
            MessageBox.Show(
                "Prosseguir global exige uma tecla F1–F12.",
                "Ajustes",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var settings = new HotkeySettings(advanceKey.ToString(), stopwatchKey.ToString());
        try
        {
            _hotkeySettingsStore.Save(settings);
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(ex.Message, "Ajustes", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        ApplyHotkeySettings(settings);
        // Force re-register global Advance with the new VK while a routine is active.
        UnregisterRoutineAdvanceHotkey();
        SyncRoutineAdvanceHotkeyRegistration();
    }

    private void ApplyHotkeySettings(HotkeySettings settings)
    {
        _hotkeySettings = settings;

        if (!TryParseHotkey(settings.RoutineAdvanceKey, out _routineAdvanceKey))
            _routineAdvanceKey = Key.F8;
        if (!TryParseHotkey(settings.StopwatchToggleKey, out _stopwatchToggleKey))
            _stopwatchToggleKey = Key.F9;

        SettingsAdvanceKey.Text = _routineAdvanceKey.ToString();
        SettingsStopwatchKey.Text = _stopwatchToggleKey.ToString();
        UpdateHotkeyHints();
    }

    private void UpdateHotkeyHints()
    {
        StopwatchHotkeyHint.Text = $"{_stopwatchToggleKey} pausar/retomar cronômetro";
        RoutineHotkeyHint.Text = $"Atalho: {_routineAdvanceKey} = Prosseguir";
    }

    private static bool TryParseHotkey(string text, out Key key) =>
        Enum.TryParse(text, ignoreCase: true, out key) && key != Key.None;

    private bool TryToggleStopwatchPauseResume() =>
        ApplyStopwatchAction(PlayPauseToggle.Resolve(_stopwatch.State, canStartFromIdle: false));

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        var helper = new WindowInteropHelper(this);
        _hwndSource = HwndSource.FromHwnd(helper.Handle);
        _hwndSource?.AddHook(WndProc);
        SyncRoutineAdvanceHotkeyRegistration();

        // Fundo flat canvas (evita Mica/Transparent = tela preta).
        Background = (System.Windows.Media.Brush)FindResource("Brush.Canvas");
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
            var expanded = RoutineExpansion.Expand(
                _routineSteps.Select(s => (
                    s.Name,
                    TimeSpan.FromMinutes(s.Minutes) + TimeSpan.FromSeconds(s.Seconds),
                    s.Repeat)));
            definition = new RoutineDefinition(name, expanded);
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
            RoutineStepDisplay.Text = $"Passo {_routineRunner.CurrentStepIndex + 1}: {step.Name}";
        else
            RoutineStepDisplay.Text = "Passo: —";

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

        var vk = VirtualKeyMap.FromWpfKey(_routineAdvanceKey);
        if (vk is null)
            return;

        if (RegisterHotKey(hwnd, RoutineAdvanceHotkeyId, ModNoRepeat, vk.Value))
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

    private void AdhdAdd_Click(object sender, RoutedEventArgs e)
    {
        _adhdEditingId = null;
        AdhdName.Text = string.Empty;
        AdhdAwaySeconds.Text = "30";
        _adhdAllowedIds.Clear();
        RefreshAdhdWindowList();
        ShowEditor(AdhdListPane, AdhdEditorPane);
    }

    private void AdhdEdit_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;

        try
        {
            var dto = JsonSerializer.Deserialize<AdhdPresetDto>(card.Config.OptionsJson, PresetJsonOptions)
                ?? throw new InvalidOperationException("OptionsJson de ADHD inválido.");
            _adhdEditingId = card.Id;
            AdhdName.Text = card.Name;
            AdhdAwaySeconds.Text = dto.AwaySeconds.ToString();
            _adhdAllowedIds.Clear();
            foreach (var id in ResolveAllowedWindowIds(dto))
                _adhdAllowedIds.Add(id);
            RefreshAdhdWindowList();
            ShowEditor(AdhdListPane, AdhdEditorPane);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "ADHD", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void AdhdSave_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var name = AdhdName.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Informe o nome.", "ADHD", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!TrySnapshotAdhdJson(out var optionsJson))
                return;

            await PersistPresetAsync(FeatureType.Adhd, name, optionsJson, _adhdEditingId);
            ShowList(AdhdListPane, AdhdEditorPane);
            await RefreshCardsAsync(FeatureType.Adhd, _adhdCards, AdhdEmpty);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "ADHD", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void AdhdEditorCancel_Click(object sender, RoutedEventArgs e)
    {
        ShowList(AdhdListPane, AdhdEditorPane);
        await RefreshCardsAsync(FeatureType.Adhd, _adhdCards, AdhdEmpty);
    }

    private void AdhdPlay_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;
        ApplyPresetAndStart(card.Config);
    }

    private async void AdhdDelete_Click(object sender, RoutedEventArgs e)
    {
        if (CardFromSender(sender) is not { } card)
            return;
        await DeletePresetAsync(card, FeatureType.Adhd, _adhdCards, AdhdEmpty, "ADHD");
    }

    private void AdhdAllowedAdd_Click(object sender, RoutedEventArgs e)
    {
        var windowId = (AdhdWindowList.SelectedItem as OpenWindowInfo)?.WindowId;
        if (string.IsNullOrWhiteSpace(windowId))
        {
            MessageBox.Show("Selecione uma janela aberta na lista.", "ADHD", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_adhdAllowedIds.Any(id => string.Equals(id, windowId, StringComparison.OrdinalIgnoreCase)))
            return;

        _adhdAllowedIds.Add(windowId);
    }

    private void AdhdAllowedRemove_Click(object sender, RoutedEventArgs e)
    {
        if (AdhdAllowedList.SelectedItem is string selected)
            _adhdAllowedIds.Remove(selected);
    }

    private void AdhdRefreshWindows_Click(object sender, RoutedEventArgs e) => RefreshAdhdWindowList();

    private void RefreshAdhdWindowList()
    {
        try
        {
            var selectedId = (AdhdWindowList.SelectedItem as OpenWindowInfo)?.WindowId;
            var windows = _openWindowEnumerator.ListOpenWindows();
            _adhdWindows.Clear();
            foreach (var window in windows)
                _adhdWindows.Add(window);

            if (!string.IsNullOrWhiteSpace(selectedId))
            {
                var match = _adhdWindows.FirstOrDefault(w =>
                    string.Equals(w.WindowId, selectedId, StringComparison.OrdinalIgnoreCase));
                if (match is not null)
                    AdhdWindowList.SelectedItem = match;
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

            if (!_adhdAllowedIds.Any(x => string.Equals(x, id, StringComparison.OrdinalIgnoreCase)))
                _adhdAllowedIds.Add(id);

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

    private bool StartAdhdFromAllowedList(IReadOnlyList<string> allowedIds, int awaySeconds)
    {
        if (allowedIds.Count == 0)
        {
            MessageBox.Show(
                "Adicione ao menos uma janela permitida antes de iniciar.",
                "ADHD",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }

        try
        {
            _adhdSession.Start(allowedIds, TimeSpan.FromSeconds(awaySeconds));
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

    // --- Persistência / Play ---

    private async Task PersistPresetAsync(FeatureType featureType, string name, string optionsJson, Guid? editingId)
    {
        if (editingId is Guid id)
        {
            await _configRepository.UpdateAsync(new SavedConfig(name, featureType, optionsJson, id));
        }
        else
        {
            await _configRepository.AddAsync(new SavedConfig(name, featureType, optionsJson));
        }
    }

    private async Task DeletePresetAsync(
        PresetCardVm card,
        FeatureType featureType,
        ObservableCollection<PresetCardVm> cards,
        TextBlock emptyLabel,
        string title)
    {
        var confirm = MessageBox.Show(
            $"Excluir \"{card.Name}\"?",
            title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
            return;

        try
        {
            await _configRepository.DeleteAsync(card.Id);
            await RefreshCardsAsync(featureType, cards, emptyLabel);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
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
                NavigateTo(AppSection.Countdown, selectInList: true);
                ShowList(CountdownListPane, CountdownEditorPane);
                StartCountdownFromInputs();
                break;
            }
            case FeatureType.Pomodoro:
            {
                var dto = JsonSerializer.Deserialize<PomodoroPresetDto>(preset.OptionsJson, PresetJsonOptions)
                    ?? throw new InvalidOperationException("OptionsJson de Pomodoro inválido.");
                PomodoroFocusMinutes.Text = dto.FocusMinutes.ToString();
                PomodoroBreakMinutes.Text = dto.BreakMinutes.ToString();
                PomodoroLongBreakMinutes.Text = (dto.LongBreakMinutes ?? 15).ToString();
                PomodoroLongBreakEvery.Text = (dto.LongBreakEvery ?? 4).ToString();
                PomodoroAutoAdvance.IsChecked = dto.AutoAdvance;
                NavigateTo(AppSection.Pomodoro, selectInList: true);
                ShowList(PomodoroListPane, PomodoroEditorPane);
                StartPomodoroFromInputs();
                break;
            }
            case FeatureType.Alarm:
            {
                var dto = JsonSerializer.Deserialize<AlarmPresetDto>(preset.OptionsJson, PresetJsonOptions)
                    ?? throw new InvalidOperationException("OptionsJson de Alarme inválido.");
                AlarmTargetTime.Text = dto.Time;
                AlarmVolume.Text = dto.Volume.ToString();
                NavigateTo(AppSection.Alarm, selectInList: true);
                ShowList(AlarmListPane, AlarmEditorPane);
                ScheduleAlarmFromInputs();
                break;
            }
            case FeatureType.Routine:
            {
                var dto = JsonSerializer.Deserialize<RoutinePresetDto>(preset.OptionsJson, PresetJsonOptions)
                    ?? throw new InvalidOperationException("OptionsJson de Rotina inválido.");
                var steps = (dto.Steps ?? [])
                    .Select(s => new RoutineStepItem(s.Name, s.Minutes, s.Seconds, RoutineExpansion.EffectiveRepeat(s.Repeat)));
                ApplyRoutineStepsToUi(dto.Name ?? preset.Name, steps);
                NavigateTo(AppSection.Routine, selectInList: true);
                ShowList(RoutineListPane, RoutineEditorPane);
                LoadRoutineFromUiAndStart();
                break;
            }
            case FeatureType.Adhd:
            {
                var dto = JsonSerializer.Deserialize<AdhdPresetDto>(preset.OptionsJson, PresetJsonOptions)
                    ?? throw new InvalidOperationException("OptionsJson de ADHD inválido.");
                AdhdAwaySeconds.Text = dto.AwaySeconds.ToString();
                var allowed = ResolveAllowedWindowIds(dto);
                _adhdAllowedIds.Clear();
                foreach (var id in allowed)
                    _adhdAllowedIds.Add(id);
                NavigateTo(AppSection.Adhd, selectInList: true);
                ShowList(AdhdListPane, AdhdEditorPane);
                StartAdhdFromAllowedList(allowed, dto.AwaySeconds);
                break;
            }
            default:
                MessageBox.Show($"Tipo {preset.FeatureType} não suportado.", "HaxelTimer", MessageBoxButton.OK, MessageBoxImage.Warning);
                break;
        }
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
            !TryParsePositiveInt(PomodoroBreakMinutes.Text, "Pausa (min)", out var brk) ||
            !TryParsePositiveInt(PomodoroLongBreakMinutes.Text, "Pausa longa (min)", out var longBreak) ||
            !TryParsePositiveInt(PomodoroLongBreakEvery.Text, "A cada N focos", out var every))
            return false;

        optionsJson = JsonSerializer.Serialize(
            new PomodoroPresetDto(focus, brk, PomodoroAutoAdvance.IsChecked == true, longBreak, every),
            PresetJsonOptions);
        return true;
    }

    private bool TrySnapshotAlarmJson(out string optionsJson)
    {
        optionsJson = "{}";
        if (!TimeOnly.TryParse(AlarmTargetTime.Text, out _))
        {
            MessageBox.Show("Horário do Alarme inválido.", "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!TryParseNonNegativeInt(AlarmVolume.Text, "Volume", out var volume))
            return false;

        if (volume > 100)
        {
            MessageBox.Show("Volume deve ser um inteiro entre 0 e 100.", "Alarme", MessageBoxButton.OK, MessageBoxImage.Warning);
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
            MessageBox.Show("Nome da rotina vazio.", "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (_routineSteps.Count == 0)
        {
            MessageBox.Show("Rotina sem passos.", "Rotina", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        var dto = new RoutinePresetDto(
            name,
            _routineSteps.Select(s => new RoutineStepPresetDto(s.Name, s.Minutes, s.Seconds, s.Repeat)).ToList());
        optionsJson = JsonSerializer.Serialize(dto, PresetJsonOptions);
        return true;
    }

    private bool TrySnapshotAdhdJson(out string optionsJson)
    {
        optionsJson = "{}";
        if (!TryParsePositiveInt(AdhdAwaySeconds.Text, "Limite de ausência (s)", out var awaySeconds))
            return false;

        if (_adhdAllowedIds.Count == 0)
        {
            MessageBox.Show(
                "Adicione ao menos uma janela permitida antes de salvar.",
                "ADHD",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }

        optionsJson = JsonSerializer.Serialize(
            new AdhdPresetDto(awaySeconds, AllowedWindowIds: _adhdAllowedIds.ToList()),
            PresetJsonOptions);
        return true;
    }

    internal static IReadOnlyList<string> ResolveAllowedWindowIds(AdhdPresetDto dto)
    {
        if (dto.AllowedWindowIds is { Count: > 0 })
            return dto.AllowedWindowIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

        if (!string.IsNullOrWhiteSpace(dto.WindowId))
            return new[] { dto.WindowId.Trim() };

        return Array.Empty<string>();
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
        public RoutineStepItem(string name, int minutes, int seconds, int repeat = 1)
        {
            Name = name;
            Minutes = minutes;
            Seconds = seconds;
            Repeat = repeat;
        }

        public string Name { get; }
        public int Minutes { get; }
        public int Seconds { get; }
        public int Repeat { get; }

        public string Display =>
            Repeat > 1
                ? $"{Name} — {Minutes:00}:{Seconds:00} ×{Repeat}"
                : $"{Name} — {Minutes:00}:{Seconds:00}";
    }

    private sealed record CountdownPresetDto(int Hours, int Minutes, int Seconds);

    private sealed record PomodoroPresetDto(
        int FocusMinutes,
        int BreakMinutes,
        bool AutoAdvance,
        int? LongBreakMinutes = null,
        int? LongBreakEvery = null);

    private sealed record AlarmPresetDto(string Time, int Volume);

    private sealed record RoutinePresetDto(string Name, List<RoutineStepPresetDto> Steps);

    private sealed record RoutineStepPresetDto(string Name, int Minutes, int Seconds, int? Repeat = null);

    /// <summary>V2: allowedWindowIds; V1: windowId (migrated on load).</summary>
    internal sealed record AdhdPresetDto(
        int AwaySeconds,
        string? WindowId = null,
        List<string>? AllowedWindowIds = null);
}
