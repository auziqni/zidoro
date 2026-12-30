using System.Globalization;
using Serilog.Core;
using Serilog.Events;

namespace zidoro;

public sealed class StatusBarLogEntry : EventArgs
{
    public StatusBarLogEntry(LogEventLevel level, string message)
    {
        Level = level;
        Message = message;
    }

    public LogEventLevel Level { get; }
    public string Message { get; }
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
        var entry = new StatusBarLogEntry(
            logEvent.Level,
            logEvent.RenderMessage(CultureInfo.CurrentCulture));

        lock (_sync)
        {
            _latestEntry = entry;
            EntryEmitted?.Invoke(this, entry);
        }
    }
}
