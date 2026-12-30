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

    public StatusBarLogSink StatusBarLogSink => _statusBarLogSink;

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
            .MinimumLevel.Information()
            .WriteTo.Console(
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.Sink(_statusBarLogSink)
            .WriteTo.File(
                Path.Combine(logDirectory, "zidoro-.log"),
                rollingInterval: RollingInterval.Day,
                fileSizeLimitBytes: 10 * 1024 * 1024,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: 14,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        Log.Information("Application opened");
        base.OnStartup(e);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            Log.Information("Application closed");
            Log.CloseAndFlush();
            base.OnExit(e);
        }
        finally
        {
            _instanceMutex?.ReleaseMutex();
            _instanceMutex?.Dispose();
        }
    }
}

