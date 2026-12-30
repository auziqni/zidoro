using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Windows.AppNotifications;
using Microsoft.Windows.AppNotifications.Builder;

namespace zidoro;

public sealed record WindowsToastAction(string Label, string Command);

public sealed class WindowsToastNotificationService : IDisposable
{
    private bool _isRegistered;

    public event Action<string>? ActionInvoked;

    public void Register()
    {
        AppNotificationManager? manager = null;

        try
        {
            manager = AppNotificationManager.Default;
            manager.NotificationInvoked += OnNotificationInvoked;
            manager.Register();
            _isRegistered = true;
            ApplicationLogger.Information(
                "Windows notifications ready",
                "Registered the app to display interactive Windows notifications.");
        }
        catch (Exception exception) when (IsNotificationFailure(exception))
        {
            if (manager is not null)
            {
                manager.NotificationInvoked -= OnNotificationInvoked;
            }

            ApplicationLogger.Error(
                "Windows notifications unavailable",
                "Could not register the app for Windows notification activation.",
                exception);
        }
    }

    public void Show(
        string title,
        string description,
        IReadOnlyList<WindowsToastAction>? actions = null,
        bool isSpecial = false)
    {
        if (!_isRegistered)
        {
            return;
        }

        var builder = new AppNotificationBuilder()
            .AddArgument("action", "open")
            .AddText(title)
            .AddText(description);

        if (isSpecial)
        {
            builder
                .SetAudioEvent(AppNotificationSoundEvent.Alarm)
                .SetScenario(AppNotificationScenario.Reminder)
                .SetAppLogoOverride(
                    new Uri(CreateSpecialIconPath(), UriKind.Absolute),
                    AppNotificationImageCrop.Circle);
        }
        else
        {
            builder.SetAudioUri(new Uri("ms-winsoundevent:Notification.Default"));
        }

        if (actions is not null)
        {
            foreach (WindowsToastAction action in actions)
            {
                builder.AddButton(
                    new AppNotificationButton(action.Label)
                        .AddArgument("action", action.Command));
            }
        }

        try
        {
            AppNotificationManager.Default.Show(builder.BuildNotification());
            ApplicationLogger.Information(
                "Windows notification shown",
                $"title={title}; actionCount={actions?.Count ?? 0}.");
        }
        catch (Exception exception) when (
            IsNotificationFailure(exception) || (isSpecial && IsSpecialAssetFailure(exception)))
        {
            ApplicationLogger.Error(
                isSpecial ? "Special Windows notification failed" : "Windows notification failed",
                $"Could not show notification '{title}'.",
                exception);
        }
    }

    public void Dispose()
    {
        if (!_isRegistered)
        {
            return;
        }

        try
        {
            AppNotificationManager manager = AppNotificationManager.Default;
            manager.NotificationInvoked -= OnNotificationInvoked;
            manager.Unregister();
        }
        catch (Exception exception) when (IsNotificationFailure(exception))
        {
            ApplicationLogger.Error(
                "Windows notification shutdown failed",
                "Could not unregister the app notification manager.",
                exception);
        }
        finally
        {
            _isRegistered = false;
        }
    }

    private void OnNotificationInvoked(
        AppNotificationManager sender,
        AppNotificationActivatedEventArgs args)
    {
        if (args.Arguments.TryGetValue("action", out string? action) &&
            !string.IsNullOrWhiteSpace(action))
        {
            ActionInvoked?.Invoke(action);
        }
    }

    private static bool IsNotificationFailure(Exception exception) =>
        exception is COMException or InvalidOperationException or DllNotFoundException or TypeInitializationException;

    private static bool IsSpecialAssetFailure(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or ExternalException or ArgumentException;

    private static string CreateSpecialIconPath()
    {
        string directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "zidoro",
            "notifications");
        Directory.CreateDirectory(directory);

        string path = Path.Combine(directory, "focus-critical.png");
        using var bitmap = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        using (var brush = new SolidBrush(Color.Firebrick))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);
            graphics.FillEllipse(brush, 2, 2, 60, 60);
        }

        bitmap.Save(path, ImageFormat.Png);
        return path;
    }
}
