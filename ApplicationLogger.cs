using Serilog;
using Serilog.Events;

namespace zidoro;

internal static class ApplicationLogger
{
    public static void Debug(string title, string description) =>
        Write(LogEventLevel.Debug, title, description);

    public static void Information(string title, string description) =>
        Write(LogEventLevel.Information, title, description);

    public static void Warning(string title, string description, Exception? exception = null) =>
        Write(LogEventLevel.Warning, title, description, exception);

    public static void Error(string title, string description, Exception? exception = null) =>
        Write(LogEventLevel.Error, title, description, exception);

    public static void Success(string title, string description) =>
        Write(LogEventLevel.Information, title, description, customLevel: ApplicationLogLevel.Success);

    private static void Write(
        LogEventLevel level,
        string title,
        string description,
        Exception? exception = null,
        string? customLevel = null)
    {
        ILogger logger = Log
            .ForContext(ApplicationLogLevel.TitlePropertyName, title)
            .ForContext(ApplicationLogLevel.DescriptionPropertyName, description);

        if (customLevel is not null)
        {
            logger = logger.ForContext(ApplicationLogLevel.PropertyName, customLevel);
        }

        logger.Write(level, exception, "{LogTitle}: {LogDescription}", title, description);
    }
}
