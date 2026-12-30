using System.ComponentModel;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Serilog;
using Serilog.Events;
using WpfApplication = System.Windows.Application;
using WpfMessageBox = System.Windows.MessageBox;

namespace zidoro;

public partial class MainWindow : Window
{
    private readonly SessionTimer _sessionTimer = new();
    private readonly TrayIconService _trayIcon;
    private readonly LastProjectStore _lastProjectStore = new();
    private readonly PostgresDatabase _database = new();
    private readonly StatusBarLogSink _statusBarLogSink;
    private readonly DispatcherTimer _projectSaveTimer;
    private readonly ObservableCollection<SessionTask> _sessionTasks = new();
    private GlobalHotKeyService? _showHotKey;
    private string _lastSavedProject = string.Empty;
    private bool _projectPersistenceUnavailable;
    private bool _databaseInitializationStarted;
    private bool _timerSettingsReady;
    private bool _isExiting;
    private SessionState _previousState = SessionState.Idle;

    public MainWindow()
    {
        InitializeComponent();
        _statusBarLogSink = ((App)WpfApplication.Current).StatusBarLogSink;
        _statusBarLogSink.EntryEmitted += StatusBarLogSink_EntryEmitted;
        DisplayStatusLog(_statusBarLogSink.LatestEntry);
        _trayIcon = new TrayIconService();
        _trayIcon.OpenRequested += TrayIcon_OpenRequested;
        _trayIcon.ExitRequested += TrayIcon_ExitRequested;
        _projectSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _projectSaveTimer.Tick += ProjectSaveTimer_Tick;
        TaskItemsControl.ItemsSource = _sessionTasks;
        _sessionTimer.Updated += SessionTimer_Updated;
        _sessionTimer.SessionEnded += SessionTimer_SessionEnded;
        Loaded += MainWindow_Loaded;
        SourceInitialized += MainWindow_SourceInitialized;
        LoadLastProject();
        ProjectTextBox.TextChanged += ProjectTextBox_TextChanged;
        UpdateTimerDisplay();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_isExiting)
        {
            SaveLastProject();
            e.Cancel = true;
            Hide();
            Log.Information("Main window hidden to tray");
            return;
        }

        SaveLastProject();
        _projectSaveTimer.Stop();
        _sessionTimer.Dispose();
        _showHotKey?.Dispose();
        _statusBarLogSink.EntryEmitted -= StatusBarLogSink_EntryEmitted;
        _trayIcon.Dispose();
        base.OnClosing(e);
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        SaveLastProject();
        ClearSessionTasks();
        _sessionTimer.Start(
            TimeSpan.FromSeconds(_database.TimerSettings.Focus),
            TimeSpan.FromSeconds(_database.TimerSettings.Break),
            TimeSpan.FromSeconds(_database.TimerSettings.CancelTime));
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (_databaseInitializationStarted)
        {
            return;
        }

        _databaseInitializationStarted = true;
        bool databaseReady = await _database.InitializeAsync();
        _timerSettingsReady = _database.TimerSettingsLoaded;
        UpdateDatabaseStatus(databaseReady);
        UpdateTimerDisplay();
    }

    private void UpdateDatabaseStatus(bool databaseReady)
    {
        DatabaseStatusText.Text = databaseReady ? "DB: ready" : "DB: unavailable";
        DatabaseStatusText.Foreground = databaseReady
            ? System.Windows.Media.Brushes.ForestGreen
            : System.Windows.Media.Brushes.Firebrick;
    }

    private async void SessionTimer_SessionEnded(object? sender, SessionEndedEventArgs result)
    {
        if (!result.ShouldPersist)
        {
            return;
        }

        bool saved = await _database.SaveSessionAsync(result);
        UpdateDatabaseStatus(saved);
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

        string level = entry.Level switch
        {
            LogEventLevel.Verbose => "TRACE",
            LogEventLevel.Debug => "DEBUG",
            LogEventLevel.Information => "INFO",
            LogEventLevel.Warning => "WARN",
            LogEventLevel.Error => "ERROR",
            LogEventLevel.Fatal => "FATAL",
            _ => entry.Level.ToString().ToUpperInvariant()
        };

        int lineBreak = entry.Message.IndexOfAny(['\r', '\n']);
        string message = lineBreak < 0 ? entry.Message : entry.Message[..lineBreak];
        LatestLogText.Text = $"{level}: {message}";
        LatestLogText.ToolTip = entry.Message;
        LatestLogText.Foreground = entry.Level switch
        {
            LogEventLevel.Warning => System.Windows.Media.Brushes.DarkGoldenrod,
            LogEventLevel.Error or LogEventLevel.Fatal => System.Windows.Media.Brushes.Firebrick,
            _ => System.Windows.SystemColors.ControlTextBrush
        };
    }

    private void SessionActionButton_Click(object sender, RoutedEventArgs e)
    {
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
        if (_sessionTimer.State == SessionState.Break)
        {
            _sessionTimer.MoreTime();
        }
        else if (_sessionTimer.State == SessionState.Hyper)
        {
            _sessionTimer.TakeBreak();
        }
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
        Log.Information("Task removed: {TaskText}", task.Text);
    }

    private void SessionTimer_Updated(object? sender, EventArgs e)
    {
        UpdateTimerDisplay();
    }

    private void ProjectTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        _sessionTimer.SetProjectName(ProjectTextBox.Text);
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
            Log.Error(exception, "Could not register the global hotkey");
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

    private void TrayIcon_ExitRequested(object? sender, EventArgs e)
    {
        _isExiting = true;
        WpfApplication.Current.Shutdown();
    }

    private void ShowWindow(object? sender, EventArgs e)
    {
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
            Log.Error(exception, "Could not load the last project");
            WpfMessageBox.Show(
                this,
                "The last project could not be loaded or saved. Project changes will only remain available until the app exits.",
                "Project storage unavailable",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        ProjectTextBox.Text = _lastSavedProject;
        _sessionTimer.SetProjectName(_lastSavedProject);
    }

    private void SaveLastProject()
    {
        _projectSaveTimer.Stop();
        if (_projectPersistenceUnavailable || ProjectTextBox.Text == _lastSavedProject)
        {
            return;
        }

        try
        {
            _lastProjectStore.Save(ProjectTextBox.Text);
            _lastSavedProject = ProjectTextBox.Text;
            Log.Information(
                "Project selection changed to {ProjectName}",
                string.IsNullOrWhiteSpace(_lastSavedProject) ? "tanpa project" : _lastSavedProject.Trim());
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _projectPersistenceUnavailable = true;
            Log.Error(exception, "Could not save the last project");
            WpfMessageBox.Show(
                this,
                "The project could not be saved locally. Project changes will only remain available until the app exits.",
                "Project storage unavailable",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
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
        Log.Information("Task added: {TaskText}", task.Text);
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
        StartButton.Content =
            $"Start ({_database.TimerSettings.Focus} sec focus / {_database.TimerSettings.Break} sec break)";

        bool isIdle = _sessionTimer.State == SessionState.Idle;
        if (isIdle && _previousState != SessionState.Idle)
        {
            ClearSessionTasks();
        }

        _previousState = _sessionTimer.State;

        TimeSpan displayedTime = _sessionTimer.State switch
        {
            SessionState.Idle => TimeSpan.FromSeconds(_database.TimerSettings.Focus),
            SessionState.Hyper => _sessionTimer.FocusElapsed,
            _ => _sessionTimer.Remaining
        };
        int totalSeconds = (int)Math.Ceiling(displayedTime.TotalSeconds);
        RemainingText.Text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";

        bool isBreakOrHyper = _sessionTimer.State is SessionState.Break or SessionState.Hyper;
        StartButton.IsEnabled = isIdle && _timerSettingsReady;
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
