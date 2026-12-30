using System.Windows;

namespace zidoro;

public partial class MainWindow : Window
{
    private readonly SessionTimer _sessionTimer = new();

    public MainWindow()
    {
        InitializeComponent();
        _sessionTimer.Updated += SessionTimer_Updated;
        Closed += (_, _) => _sessionTimer.Dispose();
        UpdateTimerDisplay();
    }

    private void StartButton_Click(object sender, RoutedEventArgs e)
    {
        _sessionTimer.Start();
    }

    private void TestButton_Click(object sender, RoutedEventArgs e)
    {
        _sessionTimer.Start(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(5));
    }

    private void SessionTimer_Updated(object? sender, EventArgs e)
    {
        UpdateTimerDisplay();
    }

    private void UpdateTimerDisplay()
    {
        StateText.Text = _sessionTimer.State.ToString().ToUpperInvariant();

        int totalSeconds = (int)Math.Ceiling(_sessionTimer.Remaining.TotalSeconds);
        RemainingText.Text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";

        bool isIdle = _sessionTimer.State == SessionState.Idle;
        StartButton.IsEnabled = isIdle;
        TestButton.IsEnabled = isIdle;
    }
}
