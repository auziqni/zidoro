using System.IO;
using System.Threading;
using System.Windows;
using Serilog;
using WpfApplication = System.Windows.Application;

namespace zidoro;

public partial class App : WpfApplication
{
    private const string InstanceMutexName = @"Local\zidoro";
    private Mutex? _instanceMutex;
    private readonly StatusBarLogSink _statusBarLogSink = new();
    private readonly WindowsToastNotificationService _notifications = new();

    public StatusBarLogSink StatusBarLogSink => _statusBarLogSink;
    public WindowsToastNotificationService Notifications => _notifications;

    protected override void OnStartup(StartupEventArgs e)
    {
        var instanceMutex = new Mutex(initiallyOwned: true, InstanceMutexName, out bool createdNew);
        if (!createdNew)
        {
            instanceMutex.Dispose();
            Shutdown();
            return;
        }

        _instanceMutex = instanceMutex;

        string logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "zidoro",
            "logs");

        Directory.CreateDirectory(logDirectory);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console(new ApplicationLogFormatter())
            .WriteTo.Sink(_statusBarLogSink)
            .WriteTo.File(
                new ApplicationLogFormatter(),
                Path.Combine(logDirectory, "zidoro-.log"),
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: 10 * 1024 * 1024,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: 14)
            .CreateLogger();

        _notifications.ActionInvoked += Notifications_ActionInvoked;
        _notifications.Register();
        ApplicationLogger.Information("Application opened", "The application has started.");
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _notifications.Dispose();
            ApplicationLogger.Information("Application closed", "The application is shutting down.");
            Log.CloseAndFlush();
            base.OnExit(e);
        }
        finally
        {
            _instanceMutex?.ReleaseMutex();
            _instanceMutex?.Dispose();
        }
    }

    private void Notifications_ActionInvoked(string action)
    {
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (MainWindow is MainWindow mainWindow)
            {
                mainWindow.HandleNotificationAction(action);
            }
        }));
    }
}

