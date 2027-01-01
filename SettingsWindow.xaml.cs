using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using WpfMessageBox = System.Windows.MessageBox;

namespace zidoro;

public partial class SettingsWindow : Window
{
    private static readonly Regex DurationPattern = new(@"^\d+:[0-5]\d$", RegexOptions.CultureInvariant);
    private readonly AppSettingsStore _settingsStore = new();
    private readonly AppSettings _originalSettings;

    public AppSettings? SavedSettings { get; private set; }

    public SettingsWindow(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _originalSettings = settings;

        InitializeComponent();
        WindowsThemeService.Attach(this);
        AddHandler(
            System.Windows.Input.Keyboard.PreviewKeyDownEvent,
            new System.Windows.Input.KeyEventHandler(SettingsWindow_PreviewKeyDown),
            handledEventsToo: true);
        FocusTextBox.Text = FormatDuration(settings.FocusSeconds);
        BreakTextBox.Text = FormatDuration(settings.BreakSeconds);
        CancelTimeTextBox.Text = FormatDuration(settings.CancelTimeSeconds);
        IdleReminderCheckBox.IsChecked = settings.IdleReminderEnabled;
        IdleLimitTextBox.Text = FormatDuration(settings.IdleLimitSeconds);
        IdleReminderCheckBox.Checked += IdleReminderCheckBox_Checked;
        IdleReminderCheckBox.Unchecked += IdleReminderCheckBox_Checked;
        UpdateIdleLimitEnabled();
    }

    private async void SettingsWindow_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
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

    private void IdleReminderCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        UpdateIdleLimitEnabled();
    }

    private void UpdateIdleLimitEnabled()
    {
        IdleLimitTextBox.IsEnabled = IdleReminderCheckBox.IsChecked == true;
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryParseDuration(FocusTextBox.Text, out int focusSeconds) ||
            !TryParseDuration(BreakTextBox.Text, out int breakSeconds) ||
            !TryParseDuration(CancelTimeTextBox.Text, out int cancelTimeSeconds) ||
            !TryParseDuration(IdleLimitTextBox.Text, out int idleLimitSeconds))
        {
            ShowValidationError("Enter each duration as minutes:seconds, for example 25:00.");
            return;
        }

        var settings = new AppSettings(
            focusSeconds,
            breakSeconds,
            cancelTimeSeconds,
            IdleReminderCheckBox.IsChecked == true,
            idleLimitSeconds);

        try
        {
            settings.Validate();
            SavedSettings = _settingsStore.Save(settings);
        }
        catch (InvalidDataException exception)
        {
            ShowValidationError(exception.Message);
            return;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            ApplicationLogger.Error(
                "Settings could not be saved",
                "Could not persist the updated application settings.",
                exception);
            WpfMessageBox.Show(
                this,
                "Settings could not be saved. Check the application log and try again.",
                "Settings unavailable",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        ApplicationLogger.Information(
            "Settings changed",
            $"focus={_originalSettings.FocusSeconds}s->{settings.FocusSeconds}s; " +
            $"break={_originalSettings.BreakSeconds}s->{settings.BreakSeconds}s; " +
            $"cancelTime={_originalSettings.CancelTimeSeconds}s->{settings.CancelTimeSeconds}s; " +
            $"idleEnabled={_originalSettings.IdleReminderEnabled}->{settings.IdleReminderEnabled}; " +
            $"idleLimit={_originalSettings.IdleLimitSeconds}s->{settings.IdleLimitSeconds}s.");
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }

    private void ShowValidationError(string message)
    {
        WpfMessageBox.Show(
            this,
            message,
            "Invalid settings",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
    }

    private static string FormatDuration(int seconds) =>
        $"{seconds / 60:00}:{seconds % 60:00}";

    private static bool TryParseDuration(string? text, out int seconds)
    {
        seconds = 0;
        string value = text?.Trim() ?? string.Empty;
        if (!DurationPattern.IsMatch(value))
        {
            return false;
        }

        int separator = value.IndexOf(':');
        if (!int.TryParse(value.AsSpan(0, separator), out int minutes) ||
            !int.TryParse(value.AsSpan(separator + 1), out int remainder))
        {
            return false;
        }

        try
        {
            seconds = checked(minutes * 60 + remainder);
            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
    }
}
