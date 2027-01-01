using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using WpfMessageBox = System.Windows.MessageBox;

namespace zidoro;

public partial class HistoryWindow : Window
{
    private readonly PostgresDatabase _database;
    private readonly ObservableCollection<SessionHistoryRecord> _sessions = new();
    private bool _isLoading;

    public bool HasChanges { get; private set; }

    public HistoryWindow(PostgresDatabase database)
    {
        ArgumentNullException.ThrowIfNull(database);
        _database = database;

        InitializeComponent();
        WindowsThemeService.Attach(this);
        AddHandler(
            System.Windows.Input.Keyboard.PreviewKeyDownEvent,
            new System.Windows.Input.KeyEventHandler(HistoryWindow_PreviewKeyDown),
            handledEventsToo: true);
        SessionsListView.ItemsSource = _sessions;
        Loaded += HistoryWindow_Loaded;
    }

    private async void HistoryWindow_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        MainWindow? mainWindow = FindMainWindow();
        if (mainWindow is not null)
        {
            await mainWindow.HandleInternalShortcutAsync(e, this);
        }
    }

    private MainWindow? FindMainWindow()
    {
        for (Window? window = Owner; window is not null; window = window.Owner)
        {
            if (window is MainWindow mainWindow)
            {
                return mainWindow;
            }
        }

        return null;
    }

    private async void HistoryWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadSessionsAsync();
    }

    private async Task LoadSessionsAsync()
    {
        _isLoading = true;
        SessionsListView.SelectedItem = null;
        _sessions.Clear();
        ProjectTextBox.Clear();
        TasksTextBox.Clear();
        SetEditorEnabled(false);
        DatabaseErrorText.Text = string.Empty;
        HistoryStatusText.Text = "Loading...";

        DatabaseResult<IReadOnlyList<SessionHistoryRecord>> result =
            await _database.ReadSessionsAsync();
        if (!result.Succeeded || result.Value is null)
        {
            HistoryStatusText.Text = "Database unavailable";
            DatabaseErrorText.Text = "History could not be loaded. The timer continues to run.";
            _isLoading = false;
            return;
        }

        foreach (SessionHistoryRecord session in result.Value)
        {
            _sessions.Add(session);
        }

        HistoryStatusText.Text = $"{_sessions.Count} session(s)";
        _isLoading = false;
    }

    private void SessionsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isLoading || SessionsListView.SelectedItem is not SessionHistoryRecord session)
        {
            SetEditorEnabled(false);
            return;
        }

        ProjectTextBox.Text = session.Project;
        TasksTextBox.Text = session.TasksDisplay;
        SetEditorEnabled(true);
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (SessionsListView.SelectedItem is not SessionHistoryRecord session)
        {
            return;
        }

        string[] tasks = TasksTextBox.Text.Split(
            ['\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        SaveButton.IsEnabled = false;
        bool updated = await _database.UpdateSessionAsync(
            session.Id,
            ProjectTextBox.Text,
            tasks);
        if (!updated)
        {
            DatabaseErrorText.Text = "The session could not be updated. Check the database connection and log.";
            SaveButton.IsEnabled = true;
            return;
        }

        HasChanges = true;
        await LoadSessionsAsync();
        HistoryStatusText.Text = "Session updated.";
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (SessionsListView.SelectedItem is not SessionHistoryRecord session)
        {
            return;
        }

        MessageBoxResult confirmation = WpfMessageBox.Show(
            this,
            $"Permanently delete the session from {session.DateDisplay} at {session.StartedDisplay}?",
            "Confirm session deletion",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        DeleteButton.IsEnabled = false;
        bool deleted = await _database.DeleteSessionAsync(session.Id);
        if (!deleted)
        {
            DatabaseErrorText.Text = "The session could not be deleted. Check the database connection and log.";
            DeleteButton.IsEnabled = true;
            return;
        }

        HasChanges = true;
        await LoadSessionsAsync();
        HistoryStatusText.Text = "Session deleted.";
    }

    private void SetEditorEnabled(bool enabled)
    {
        ProjectTextBox.IsEnabled = enabled;
        TasksTextBox.IsEnabled = enabled;
        SaveButton.IsEnabled = enabled;
        DeleteButton.IsEnabled = enabled;
    }
}
