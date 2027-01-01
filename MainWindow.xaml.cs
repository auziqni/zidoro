using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Serilog.Events;
using WpfApplication = System.Windows.Application;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;
using WpfMessageBox = System.Windows.MessageBox;

namespace zidoro;

public partial class MainWindow : Window
{
    private readonly SessionTimer _sessionTimer = new();
    private readonly TrayIconService _trayIcon;
    private readonly LastProjectStore _lastProjectStore = new();
    private readonly AppSettingsStore _settingsStore = new();
    private readonly PostgresDatabase _database = new();
    private readonly WindowsToastNotificationService _notifications;
    private readonly StatusBarLogSink _statusBarLogSink;
    private readonly DispatcherTimer _projectSaveTimer;
    private readonly ObservableCollection<SessionTask> _sessionTasks = new();
    private readonly ObservableCollection<string> _previousProjects = new();
    private readonly DispatcherTimer _idleReminderTimer;
    private AppSettings? _settings;
    private TimeSpan _idleElapsed;
    private long _lastIdleTimestamp;
    private GlobalHotKeyService? _showHotKey;
    private string _lastSavedProject = string.Empty;
    private bool _projectPersistenceUnavailable;
    private bool _databaseInitializationStarted;
    private int _auxiliaryWindowCount;
    private bool _deviceSuspended;
    private bool _isExiting;
    private Task _sessionSaveTasks = Task.CompletedTask;
    private SessionState _previousState = SessionState.Idle;

    public MainWindow()
    {
        InitializeComponent();
        WindowsThemeService.Attach(this);
        try
        {
            _settings = _settingsStore.LoadOrCreate();
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or
                InvalidOperationException or OverflowException)
        {
            ApplicationLogger.Error(
                "Application settings unavailable",
                "The local settings could not be loaded or validated.",
                exception);
        }

        var app = (App)WpfApplication.Current;
        _notifications = app.Notifications;
        _statusBarLogSink = app.StatusBarLogSink;
        _statusBarLogSink.EntryEmitted += StatusBarLogSink_EntryEmitted;
        DisplayStatusLog(_statusBarLogSink.LatestEntry);
        _trayIcon = new TrayIconService();
        _trayIcon.OpenRequested += TrayIcon_OpenRequested;
        _trayIcon.ExitRequested += TrayIcon_ExitRequested;
        _projectSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _projectSaveTimer.Tick += ProjectSaveTimer_Tick;
        _idleReminderTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _idleReminderTimer.Tick += IdleReminderTimer_Tick;
        _lastIdleTimestamp = Stopwatch.GetTimestamp();
        _idleReminderTimer.Start();
        ProjectComboBox.ItemsSource = _previousProjects;
        TaskItemsControl.ItemsSource = _sessionTasks;
        _sessionTimer.Updated += SessionTimer_Updated;
        _sessionTimer.SessionEnded += SessionTimer_SessionEnded;
        _sessionTimer.FocusMilestoneReached += SessionTimer_FocusMilestoneReached;
        _sessionTimer.FocusEnded += SessionTimer_FocusEnded;
        _sessionTimer.BreakEnded += SessionTimer_BreakEnded;
        SystemEvents.SessionSwitch += SystemEvents_SessionSwitch;
        SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
        SystemEvents.SessionEnding += SystemEvents_SessionEnding;
        Loaded += MainWindow_Loaded;
        SourceInitialized += MainWindow_SourceInitialized;
        LoadLastProject();
        ProjectComboBox.AddHandler(
            System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent,
            new System.Windows.Controls.TextChangedEventHandler(ProjectComboBox_TextChanged));
        ProjectComboBox.SelectionChanged += ProjectComboBox_SelectionChanged;
        UpdateTimerDisplay();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_isExiting)
        {
            SaveLastProject();
            e.Cancel = true;
            Hide();
            ApplicationLogger.Information(
                "Main window hidden",
                "The main window was hidden to the system tray.");
            return;
        }

        SaveLastProject();
        _idleReminderTimer.Stop();
        _idleReminderTimer.Tick -= IdleReminderTimer_Tick;
        SystemEvents.SessionSwitch -= SystemEvents_SessionSwitch;
        SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
        SystemEvents.SessionEnding -= SystemEvents_SessionEnding;
        _projectSaveTimer.Stop();
        _sessionTimer.Dispose();
        _showHotKey?.Dispose();
        _statusBarLogSink.EntryEmitted -= StatusBarLogSink_EntryEmitted;
        _trayIcon.Dispose();
        base.OnClosing(e);
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        StartConfiguredSession();
    }

    private void StartConfiguredSession()
    {
        if (_settings is null)
        {
            ApplicationLogger.Error(
                "Focus session unavailable",
                "The session could not start because application settings are unavailable.");
            return;
        }

        SaveLastProject();
        ClearSessionTasks();
        _sessionTimer.Start(
            TimeSpan.FromSeconds(_settings.FocusSeconds),
            TimeSpan.FromSeconds(_settings.BreakSeconds),
            TimeSpan.FromSeconds(_settings.CancelTimeSeconds));
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (_databaseInitializationStarted)
        {
            return;
        }

        _databaseInitializationStarted = true;
        bool databaseReady = await _database.InitializeAsync();
        if (databaseReady)
        {
            foreach (string project in _database.PreviousProjects)
            {
                AddProjectToHistory(project);
            }
        }

        UpdateDatabaseStatus(databaseReady);
        UpdateTimerDisplay();
        await RefreshDailySummaryAsync();
        if (_settings is null)
        {
            WpfMessageBox.Show(
                this,
                "Settings could not be loaded. Timer controls remain unavailable until the local configuration is repaired.",
                "Settings unavailable",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void UpdateDatabaseStatus(bool databaseReady)
    {
        DatabaseStatusText.Text = databaseReady ? "DB: ready" : "DB: unavailable";
        DatabaseStatusText.Foreground = databaseReady
            ? System.Windows.Media.Brushes.LightGreen
            : System.Windows.Media.Brushes.LightCoral;
    }

    private async Task RefreshDailySummaryAsync()
    {
        DatabaseResult<DailySummary> result =
            await _database.ReadDailySummaryAsync(DateOnly.FromDateTime(DateTime.Today));
        if (!result.Succeeded || result.Value is null)
        {
            DailySummaryText.Text = "Today's summary is unavailable.";
            ProjectSummaryText.Text = "The timer continues to run.";
            return;
        }

        DailySummary summary = result.Value;
        DailySummaryText.Text =
            $"Focus: {SessionDurationFormatter.Format(TimeSpan.FromSeconds(summary.TotalFocusSeconds))}  " +
            $"| Sessions: {summary.SessionCount}";
        ProjectSummaryText.Text = summary.Projects.Count == 0
            ? "By project: none"
            : "By project: " + string.Join(
                "  |  ",
                summary.Projects.Select(project =>
                    $"{project.Project}: {SessionDurationFormatter.Format(TimeSpan.FromSeconds(project.FocusSeconds))}"));
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        OpenSettingsWindow(this);
    }

    private void OpenSettingsWindow(Window owner)
    {
        if (_settings is null)
        {
            WpfMessageBox.Show(
                owner,
                "Settings are unavailable because the local configuration could not be loaded.",
                "Settings unavailable",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        _auxiliaryWindowCount++;
        try
        {
            var window = new SettingsWindow(_settings) { Owner = owner };
            if (window.ShowDialog() == true && window.SavedSettings is AppSettings savedSettings)
            {
                _settings = savedSettings;
                _idleElapsed = TimeSpan.Zero;
                UpdateTimerDisplay();
            }
        }
        finally
        {
            _auxiliaryWindowCount--;
            _lastIdleTimestamp = Stopwatch.GetTimestamp();
        }
    }

    private async void HistoryButton_Click(object sender, RoutedEventArgs e)
    {
        await OpenHistoryWindowAsync(this);
    }

    private async Task OpenHistoryWindowAsync(Window owner)
    {
        _auxiliaryWindowCount++;
        try
        {
            var window = new HistoryWindow(_database) { Owner = owner };
            window.ShowDialog();
            if (window.HasChanges)
            {
                await RefreshDailySummaryAsync();
                bool databaseReady = await _database.InitializeAsync();
                if (databaseReady)
                {
                    _previousProjects.Clear();
                    foreach (string project in _database.PreviousProjects)
                    {
                        AddProjectToHistory(project);
                    }
                }

                UpdateDatabaseStatus(databaseReady);
            }
        }
        finally
        {
            _auxiliaryWindowCount--;
            _lastIdleTimestamp = Stopwatch.GetTimestamp();
        }
    }

    private async void MainWindow_PreviewKeyDown(object sender, WpfKeyEventArgs e)
    {
        await HandleInternalShortcutAsync(e, this);
    }

    internal async Task HandleInternalShortcutAsync(WpfKeyEventArgs e, Window activeWindow)
    {
        bool isAltShortcut = e.Key == Key.System ||
            (System.Windows.Input.Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt;
        if (!isAltShortcut)
        {
            return;
        }

        Key key = e.Key == Key.System ? e.SystemKey : e.Key;
        switch (key)
        {
            case Key.Q:
                e.Handled = true;
                if (activeWindow is MainWindow && _auxiliaryWindowCount == 0)
                {
                    TrayIcon_ExitRequested(this, EventArgs.Empty);
                }
                else if (activeWindow is SettingsWindow or HistoryWindow)
                {
                    activeWindow.Close();
                }

                break;
            case Key.E when activeWindow is not SettingsWindow:
                e.Handled = true;
                OpenSettingsWindow(activeWindow);
                break;
            case Key.W when activeWindow is not HistoryWindow:
                e.Handled = true;
                await OpenHistoryWindowAsync(activeWindow);
                break;
            case Key.E or Key.W:
                e.Handled = true;
                break;
        }
    }

    private void IdleReminderTimer_Tick(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        if (_sessionTimer.State != SessionState.Idle || _deviceSuspended ||
            _settings is null || !_settings.IdleReminderEnabled)
        {
            _idleElapsed = TimeSpan.Zero;
            _lastIdleTimestamp = now;
            return;
        }

        if (_auxiliaryWindowCount > 0 || (IsVisible && IsActive))
        {
            _lastIdleTimestamp = now;
            return;
        }

        _idleElapsed += Stopwatch.GetElapsedTime(_lastIdleTimestamp, now);
        _lastIdleTimestamp = now;
        if (_idleElapsed < TimeSpan.FromSeconds(_settings.IdleLimitSeconds))
        {
            return;
        }

        _notifications.Show(
            "Time to focus?",
            "Zidoro is idle. Start a focus session when you are ready.",
            [new WindowsToastAction("Start", "start")]);
        ApplicationLogger.Information(
            "Idle reminder shown",
            $"state=IDLE; limit={_settings.IdleLimitSeconds}s.");
        _idleElapsed = TimeSpan.Zero;
    }

    private async void SessionTimer_SessionEnded(object? sender, SessionEndedEventArgs result)
    {
        if (!result.ShouldPersist)
        {
            return;
        }

        Task<bool> saveTask = Task.Run(() => _database.SaveSessionAsync(result));
        _sessionSaveTasks = Task.WhenAll(_sessionSaveTasks, saveTask);
        bool saved = await saveTask;
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
        {
            return;
        }

        UpdateDatabaseStatus(saved);
        if (saved)
        {
            AddProjectToHistory(result.ProjectName);
        }

        await RefreshDailySummaryAsync();
    }

    private void StatusBarLogSink_EntryEmitted(object? sender, StatusBarLogEntry entry)
    {
        if (Dispatcher.CheckAccess())
        {
            DisplayStatusLog(entry);
            return;
        }

        if (!Dispatcher.HasShutdownStarted && !Dispatcher.HasShutdownFinished)
        {
            Dispatcher.BeginInvoke(new Action(() => DisplayStatusLog(entry)));
        }
    }

    private void DisplayStatusLog(StatusBarLogEntry? entry)
    {
        if (entry is null)
        {
            LatestLogText.Text = "No recent events";
            return;
        }

        bool isSuccess = entry.CustomLevel == ApplicationLogLevel.Success;
        int lineBreak = entry.Title.IndexOfAny(['\r', '\n']);
        LatestLogText.Text = lineBreak < 0 ? entry.Title : entry.Title[..lineBreak];
        LatestLogText.ToolTip = entry.Description;
        LatestLogText.Foreground = isSuccess
            ? System.Windows.Media.Brushes.LightGreen
            : entry.Level switch
            {
                LogEventLevel.Warning => System.Windows.Media.Brushes.Gold,
                LogEventLevel.Error or LogEventLevel.Fatal => System.Windows.Media.Brushes.LightCoral,
                _ => System.Windows.Media.Brushes.Gainsboro
            };
    }

    private void SessionActionButton_Click(object sender, RoutedEventArgs e)
    {
        ApplySessionAction();
    }

    private void ApplySessionAction()
    {
        if (_sessionTimer.State == SessionState.Idle)
        {
            ApplicationLogger.Warning(
                "Stale notification action",
                "Ignored the session action because no session is active.");
            return;
        }

        if (_sessionTimer.CanCancel)
        {
            _sessionTimer.Cancel();
        }
        else
        {
            _sessionTimer.EndNow();
        }
    }

    private void BreakActionButton_Click(object sender, RoutedEventArgs e)
    {
        ApplyBreakAction();
    }

    private void ApplyBreakAction()
    {
        if (_sessionTimer.State == SessionState.Break)
        {
            _sessionTimer.MoreTime();
        }
        else if (_sessionTimer.State == SessionState.Hyper)
        {
            _sessionTimer.TakeBreak();
        }
        else
        {
            ApplicationLogger.Warning(
                "Stale notification action",
                "Ignored the break action because the session is no longer in break or hyper focus.");
        }
    }

    internal void HandleNotificationAction(string action)
    {
        switch (action)
        {
            case "open":
                ShowWindow(this, EventArgs.Empty);
                break;
            case "start":
                if (_sessionTimer.State == SessionState.Idle && _settings is not null)
                {
                    ApplicationLogger.Information(
                        "Idle reminder used for Start",
                        "The idle reminder Start action began a focus session.");
                    StartConfiguredSession();
                }
                else
                {
                    LogStaleNotificationAction("start");
                }
                break;
            case "cancel":
                if (_sessionTimer.CanCancel)
                {
                    _sessionTimer.Cancel();
                }
                else
                {
                    LogStaleNotificationAction("cancel");
                }
                break;
            case "end-now":
                if (_sessionTimer.State != SessionState.Idle)
                {
                    _sessionTimer.EndNow();
                }
                else
                {
                    LogStaleNotificationAction("end-now");
                }
                break;
            case "more-time":
                if (_sessionTimer.State == SessionState.Break)
                {
                    _sessionTimer.MoreTime();
                }
                else
                {
                    LogStaleNotificationAction("more-time");
                }
                break;
            case "take-break":
                if (_sessionTimer.State == SessionState.Hyper)
                {
                    _sessionTimer.TakeBreak();
                }
                else
                {
                    LogStaleNotificationAction("take-break");
                }
                break;
            default:
                ApplicationLogger.Warning(
                    "Unknown notification action",
                    $"Ignored unsupported action '{action}'.");
                break;
        }
    }

    private static void LogStaleNotificationAction(string action)
    {
        ApplicationLogger.Warning(
            "Stale notification action",
            $"Ignored '{action}' because the session is no longer in the required state.");
    }

    private void AddTaskButton_Click(object sender, RoutedEventArgs e)
    {
        AddTask();
    }

    private void TaskTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter)
        {
            e.Handled = true;
            AddTask();
        }
    }

    private void RemoveTaskButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement element || element.Tag is not SessionTask task)
        {
            throw new InvalidOperationException("The task removal button has no task attached.");
        }

        if (!_sessionTasks.Remove(task))
        {
            throw new InvalidOperationException("The selected task is no longer in the session.");
        }

        _sessionTimer.SetTasks(_sessionTasks.Select(item => item.Text));
        ApplicationLogger.Debug("Task removed", $"Removed task: {task.Text}");
    }

    private void SessionTimer_Updated(object? sender, EventArgs e)
    {
        UpdateTimerDisplay();
    }

    private void SessionTimer_FocusMilestoneReached(object? sender, FocusMilestoneEventArgs e)
    {
        string minutes = e.Milestone.TotalMinutes.ToString("0");
        _notifications.Show(
            $"{minutes} minutes focused",
            $"You have reached {minutes} minutes of focus.",
            GetNotificationActions(),
            isSpecial: e.IsSpecial);
    }

    private void SessionTimer_FocusEnded(object? sender, EventArgs e)
    {
        _notifications.Show(
            "Focus ended",
            "Your focus timer is over. Break has started.",
            GetNotificationActions());
    }

    private void SessionTimer_BreakEnded(object? sender, EventArgs e)
    {
        _notifications.Show("Break ended", "Your break is over.");
    }

    private IReadOnlyList<WindowsToastAction> GetNotificationActions()
    {
        return _sessionTimer.State switch
        {
            SessionState.Focus when _sessionTimer.CanCancel =>
                [new WindowsToastAction("Batal", "cancel")],
            SessionState.Focus =>
                [new WindowsToastAction("Akhiri Sekarang", "end-now")],
            SessionState.Break =>
                [
                    new WindowsToastAction("End Now", "end-now"),
                    new WindowsToastAction("More Time", "more-time")
                ],
            SessionState.Hyper =>
                [
                    new WindowsToastAction("End Now", "end-now"),
                    new WindowsToastAction("Ambil Break", "take-break")
                ],
            _ => Array.Empty<WindowsToastAction>()
        };
    }

    private void ProjectComboBox_TextChanged(
        object sender,
        System.Windows.Controls.TextChangedEventArgs e)
    {
        UpdateProjectSelection();
    }

    private void ProjectComboBox_SelectionChanged(
        object sender,
        System.Windows.Controls.SelectionChangedEventArgs e)
    {
        UpdateProjectSelection();
    }

    private void UpdateProjectSelection()
    {
        _sessionTimer.SetProjectName(ProjectComboBox.Text);
        _projectSaveTimer.Stop();
        _projectSaveTimer.Start();
    }

    private void ProjectSaveTimer_Tick(object? sender, EventArgs e)
    {
        SaveLastProject();
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        var source = (HwndSource?)PresentationSource.FromVisual(this)
            ?? throw new InvalidOperationException("The main window handle is unavailable.");

        try
        {
            _showHotKey = new GlobalHotKeyService(source);
            _showHotKey.Pressed += ShowWindow;
        }
        catch (Win32Exception exception)
        {
            ApplicationLogger.Error(
                "Global hotkey registration failed",
                "Could not register Ctrl+Alt+P.",
                exception);
            WpfMessageBox.Show(
                this,
                "Ctrl+Alt+P could not be registered. Another application may already use it.",
                "Hotkey unavailable",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void TrayIcon_OpenRequested(object? sender, EventArgs e)
    {
        ShowWindow(sender, e);
    }

    private async void TrayIcon_ExitRequested(object? sender, EventArgs e)
    {
        if (_isExiting)
        {
            return;
        }

        MessageBoxResult confirmation = WpfMessageBox.Show(
            this,
            "Are you sure you want to quit zidoro?",
            "Confirm quit",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question,
            MessageBoxResult.No);
        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        EndActiveSessionForSystemEvent("quit");
        _isExiting = true;
        await _sessionSaveTasks;
        WpfApplication.Current.Shutdown();
    }

    private void SystemEvents_SessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock)
        {
            HandleSystemLifecycleEvent("lock", suspendIdleReminder: true);
        }
        else if (e.Reason == SessionSwitchReason.SessionUnlock)
        {
            HandleSystemLifecycleEvent("unlock", refreshDisplay: true);
        }
    }

    private void SystemEvents_PowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend)
        {
            HandleSystemLifecycleEvent("sleep", waitForSessionSave: true, suspendIdleReminder: true);
        }
        else if (e.Mode == PowerModes.Resume)
        {
            HandleSystemLifecycleEvent("wake", refreshDisplay: true);
        }
    }

    private void SystemEvents_SessionEnding(object? sender, SessionEndingEventArgs e)
    {
        HandleSystemLifecycleEvent(
            e.Reason.ToString(),
            waitForSessionSave: true,
            exitApplication: true);
    }

    private void HandleSystemLifecycleEvent(
        string reason,
        bool waitForSessionSave = false,
        bool exitApplication = false,
        bool refreshDisplay = false,
        bool suspendIdleReminder = false)
    {
        if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
        {
            return;
        }

        bool isDispatcherThread = Dispatcher.CheckAccess();
        if (isDispatcherThread)
        {
            PrepareForSystemLifecycleEvent(
                reason,
                exitApplication,
                refreshDisplay,
                suspendIdleReminder);
        }
        else
        {
            Dispatcher.Invoke(() => PrepareForSystemLifecycleEvent(
                reason,
                exitApplication,
                refreshDisplay,
                suspendIdleReminder));
        }

        if (!waitForSessionSave)
        {
            return;
        }

        _sessionSaveTasks.GetAwaiter().GetResult();
    }

    private void PrepareForSystemLifecycleEvent(
        string reason,
        bool exitApplication,
        bool refreshDisplay,
        bool suspendIdleReminder)
    {
        EndActiveSessionForSystemEvent(reason);
        _deviceSuspended = suspendIdleReminder;
        _idleElapsed = TimeSpan.Zero;
        _lastIdleTimestamp = Stopwatch.GetTimestamp();
        if (exitApplication)
        {
            _isExiting = true;
        }

        if (refreshDisplay)
        {
            UpdateTimerDisplay();
        }
    }

    private void EndActiveSessionForSystemEvent(string reason)
    {
        SessionState state = _sessionTimer.State;
        bool shouldCancel = _sessionTimer.CanCancel;
        string action = state == SessionState.Idle
            ? "none"
            : shouldCancel
                ? "Batal"
                : "End Now";
        ApplicationLogger.Debug(
            "PC lifecycle event",
            $"event={reason}; state={state}; action={action}.");

        if (state == SessionState.Idle)
        {
            return;
        }

        if (shouldCancel)
        {
            _sessionTimer.Cancel();
        }
        else
        {
            _sessionTimer.EndNow();
        }
    }

    private void ShowWindow(object? sender, EventArgs e)
    {
        UpdateTimerDisplay();

        if (!IsVisible)
        {
            Show();
        }

        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    private void LoadLastProject()
    {
        try
        {
            _lastSavedProject = _lastProjectStore.Load();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _projectPersistenceUnavailable = true;
            ApplicationLogger.Error(
                "Last project could not be loaded",
                "Could not read the last project from local storage.",
                exception);
            WpfMessageBox.Show(
                this,
                "The last project could not be loaded or saved. Project changes will only remain available until the app exits.",
                "Project storage unavailable",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        ProjectComboBox.Text = _lastSavedProject;
        _sessionTimer.SetProjectName(_lastSavedProject);
    }

    private void SaveLastProject()
    {
        _projectSaveTimer.Stop();
        if (_projectPersistenceUnavailable || ProjectComboBox.Text == _lastSavedProject)
        {
            return;
        }

        try
        {
            _lastProjectStore.Save(ProjectComboBox.Text);
            _lastSavedProject = ProjectComboBox.Text;
            string projectName = string.IsNullOrWhiteSpace(_lastSavedProject)
                ? "tanpa project"
                : _lastSavedProject.Trim();
            ApplicationLogger.Debug(
                "Project selection changed",
                $"Selected project: {projectName}.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _projectPersistenceUnavailable = true;
            ApplicationLogger.Error(
                "Last project could not be saved",
                "Could not write the last project to local storage.",
                exception);
            WpfMessageBox.Show(
                this,
                "The project could not be saved locally. Project changes will only remain available until the app exits.",
                "Project storage unavailable",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void AddProjectToHistory(string projectName)
    {
        if (string.IsNullOrWhiteSpace(projectName) ||
            projectName.Equals("tanpa project", StringComparison.OrdinalIgnoreCase) ||
            _previousProjects.Contains(projectName, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        _previousProjects.Add(projectName);
    }

    private void AddTask()
    {
        string taskText = TaskTextBox.Text.Trim();
        if (taskText.Length == 0)
        {
            return;
        }

        var task = new SessionTask(taskText);
        _sessionTasks.Add(task);
        _sessionTimer.SetTasks(_sessionTasks.Select(item => item.Text));
        TaskTextBox.Clear();
        ApplicationLogger.Debug("Task added", $"Added task: {task.Text}");
    }

    private void ClearSessionTasks()
    {
        _sessionTasks.Clear();
        TaskTextBox.Clear();
        _sessionTimer.SetTasks(Array.Empty<string>());
    }

    private void UpdateTimerDisplay()
    {
        StateText.Text = _sessionTimer.State.ToString().ToUpperInvariant();
        _trayIcon.SetState(_sessionTimer.State);
        StartButton.Content = "Start";

        bool isIdle = _sessionTimer.State == SessionState.Idle;
        if (_sessionTimer.State != _previousState)
        {
            _idleElapsed = TimeSpan.Zero;
            _lastIdleTimestamp = Stopwatch.GetTimestamp();
        }

        if (isIdle && _previousState != SessionState.Idle)
        {
            ClearSessionTasks();
        }

        _previousState = _sessionTimer.State;

        TimeSpan displayedTime = _sessionTimer.State switch
        {
            SessionState.Idle when _settings is not null =>
                TimeSpan.FromSeconds(_settings.FocusSeconds),
            SessionState.Idle => TimeSpan.Zero,
            SessionState.Hyper => _sessionTimer.FocusElapsed,
            _ => _sessionTimer.Remaining
        };
        int totalSeconds = (int)Math.Ceiling(displayedTime.TotalSeconds);
        RemainingText.Text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";

        bool isBreakOrHyper = _sessionTimer.State is SessionState.Break or SessionState.Hyper;
        StartButton.IsEnabled = isIdle && _settings is not null;
        StartButton.Visibility = isIdle ? Visibility.Visible : Visibility.Collapsed;
        TaskTextBox.IsEnabled = !isIdle;
        AddTaskButton.IsEnabled = !isIdle;
        TaskItemsControl.IsEnabled = !isIdle;
        SessionActionButton.Visibility = isIdle ? Visibility.Collapsed : Visibility.Visible;
        SessionActionButton.IsEnabled = !isIdle;
        SessionActionButton.Content = _sessionTimer.State switch
        {
            SessionState.Focus when _sessionTimer.CanCancel => "Batal",
            SessionState.Focus => "Akhiri Sekarang",
            SessionState.Break or SessionState.Hyper => "End Now",
            _ => "Batal"
        };
        BreakActionButton.Visibility = isBreakOrHyper ? Visibility.Visible : Visibility.Collapsed;
        BreakActionButton.IsEnabled = isBreakOrHyper;
        BreakActionButton.Content = _sessionTimer.State switch
        {
            SessionState.Break => "More Time",
            SessionState.Hyper => "Ambil Break",
            _ => string.Empty
        };
    }
}
