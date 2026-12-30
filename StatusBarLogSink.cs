using System.Globalization;
using Serilog.Core;
using Serilog.Events;

namespace zidoro;

public sealed class StatusBarLogEntry : EventArgs
{
    public StatusBarLogEntry(
        LogEventLevel level,
        string title,
        string description,
        string? customLevel)
    {
        Level = level;
        Title = title;
        Description = description;
        CustomLevel = customLevel;
    }

    public LogEventLevel Level { get; }
    public string Title { get; }
    public string Description { get; }
    public string? CustomLevel { get; }
}

public sealed class StatusBarLogSink : ILogEventSink
{
    private readonly object _sync = new();
    private StatusBarLogEntry? _latestEntry;

    public event EventHandler<StatusBarLogEntry>? EntryEmitted;

    public StatusBarLogEntry? LatestEntry
    {
        get
        {
            lock (_sync)
            {
                return _latestEntry;
            }
        }
    }

    public void Emit(LogEvent logEvent)
    {
        if (logEvent.Level == LogEventLevel.Debug)
        {
            return;
        }

        string? customLevel = null;
        if (logEvent.Properties.TryGetValue(ApplicationLogLevel.PropertyName, out LogEventPropertyValue? value) &&
            value is ScalarValue { Value: string level })
        {
            customLevel = level;
        }

        string renderedMessage = logEvent.RenderMessage(CultureInfo.CurrentCulture);
        string title = GetPropertyValue(
            logEvent,
            ApplicationLogLevel.TitlePropertyName,
            renderedMessage);
        string description = GetPropertyValue(
            logEvent,
            ApplicationLogLevel.DescriptionPropertyName,
            renderedMessage);
        var entry = new StatusBarLogEntry(logEvent.Level, title, description, customLevel);

        lock (_sync)
        {
            _latestEntry = entry;
            EntryEmitted?.Invoke(this, entry);
        }
    }

    private static string GetPropertyValue(LogEvent logEvent, string propertyName, string fallback)
    {
        return logEvent.Properties.TryGetValue(propertyName, out LogEventPropertyValue? value) &&
            value is ScalarValue { Value: string text }
                ? text
                : fallback;
    }
}
