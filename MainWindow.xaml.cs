using System.ComponentModel;
using System.Windows;
using System.Windows.Interop;
using Serilog;
using WpfApplication = System.Windows.Application;
using WpfMessageBox = System.Windows.MessageBox;

namespace zidoro;

public partial class MainWindow : Window
{
    private readonly SessionTimer _sessionTimer = new();
    private readonly TrayIconService _trayIcon;
    private GlobalHotKeyService? _showHotKey;
    private bool _isExiting;

    public MainWindow()
    {
        InitializeComponent();
        _trayIcon = new TrayIconService();
        _trayIcon.OpenRequested += TrayIcon_OpenRequested;
        _trayIcon.ExitRequested += TrayIcon_ExitRequested;
        _sessionTimer.Updated += SessionTimer_Updated;
        SourceInitialized += MainWindow_SourceInitialized;
        UpdateTimerDisplay();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_isExiting)
        {
            e.Cancel = true;
            Hide();
            Log.Information("Main window hidden to tray");
            return;
        }

        _sessionTimer.Dispose();
        _showHotKey?.Dispose();
        _trayIcon.Dispose();
        base.OnClosing(e);
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        _sessionTimer.Start(
            TimeSpan.FromSeconds(30),
            TimeSpan.FromSeconds(10),
            TimeSpan.FromSeconds(5));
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

    private void SessionTimer_Updated(object? sender, EventArgs e)
    {
        UpdateTimerDisplay();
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

    private void UpdateTimerDisplay()
    {
        StateText.Text = _sessionTimer.State.ToString().ToUpperInvariant();
        _trayIcon.SetState(_sessionTimer.State);

        TimeSpan displayedTime = _sessionTimer.State == SessionState.Hyper
            ? _sessionTimer.FocusElapsed
            : _sessionTimer.Remaining;
        int totalSeconds = (int)Math.Ceiling(displayedTime.TotalSeconds);
        RemainingText.Text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";

        bool isIdle = _sessionTimer.State == SessionState.Idle;
        bool isBreakOrHyper = _sessionTimer.State is SessionState.Break or SessionState.Hyper;
        StartButton.IsEnabled = isIdle;
        StartButton.Visibility = isIdle ? Visibility.Visible : Visibility.Collapsed;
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
