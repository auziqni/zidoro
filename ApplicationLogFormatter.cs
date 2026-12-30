using System.Globalization;
using System.IO;
using Serilog.Events;
using Serilog.Formatting;

namespace zidoro;

internal static class ApplicationLogLevel
{
    public const string PropertyName = "AppLogLevel";
    public const string Success = "SUCCESS";
    public const string TitlePropertyName = "LogTitle";
    public const string DescriptionPropertyName = "LogDescription";
}

public sealed class ApplicationLogFormatter : ITextFormatter
{
    public void Format(LogEvent logEvent, TextWriter output)
    {
        string level = GetLevelName(logEvent);
        string renderedMessage = logEvent.RenderMessage(CultureInfo.CurrentCulture);
        string title = GetPropertyValue(
            logEvent,
            ApplicationLogLevel.TitlePropertyName,
            renderedMessage);
        string description = GetPropertyValue(
            logEvent,
            ApplicationLogLevel.DescriptionPropertyName,
            string.Empty);

        output.Write(logEvent.Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
        output.Write(" [");
        output.Write(level);
        output.Write("] ");
        output.Write(title);
        if (!string.IsNullOrWhiteSpace(description))
        {
            output.Write(" | ");
            output.Write(description);
        }

        output.WriteLine();

        if (logEvent.Exception is not null)
        {
            output.WriteLine(logEvent.Exception);
        }
    }

    private static string GetLevelName(LogEvent logEvent)
    {
        if (logEvent.Properties.TryGetValue(ApplicationLogLevel.PropertyName, out LogEventPropertyValue? value) &&
            value is ScalarValue { Value: string level })
        {
            return level;
        }

        return logEvent.Level.ToString();
    }

    private static string GetPropertyValue(LogEvent logEvent, string propertyName, string fallback)
    {
        return logEvent.Properties.TryGetValue(propertyName, out LogEventPropertyValue? value) &&
            value is ScalarValue { Value: string text }
                ? text
                : fallback;
    }
}
