using System.Diagnostics;
using System.Windows.Threading;

namespace zidoro;

public enum SessionState
{
    Idle,
    Focus,
    Break,
    Hyper
}

public enum SessionStatus
{
    NotSaved,
    NotFinished,
    Completed,
    HyperCompleted
}

public sealed class FocusMilestoneEventArgs(TimeSpan milestone, bool isSpecial = false) : EventArgs
{
    public TimeSpan Milestone { get; } = milestone;
    public bool IsSpecial { get; } = isSpecial;
}

public static class SessionDurationFormatter
{
    public static string Format(TimeSpan duration)
    {
        if (duration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(duration), "Duration cannot be negative.");
        }

        long totalSeconds = (long)Math.Floor(duration.TotalSeconds);
        return $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }
}

public sealed class SessionEndedEventArgs(
    TimeSpan focusDuration,
    TimeSpan focusTargetDuration,
    TimeSpan cancelTime,
    DateTimeOffset startedAt,
    DateTimeOffset focusEndedAt,
    string projectName,
    IEnumerable<string> tasks) : EventArgs
{
    public Guid Id { get; } = Guid.NewGuid();
    public TimeSpan FocusDuration { get; } = focusDuration;
    public TimeSpan FocusTargetDuration { get; } = focusTargetDuration;
    public TimeSpan CancelTime { get; } = cancelTime;
    public int FocusDurationSeconds { get; } = (int)Math.Floor(focusDuration.TotalSeconds);
    public string FocusDurationText => SessionDurationFormatter.Format(FocusDuration);
    public DateTimeOffset StartedAt { get; } = startedAt;
    public DateTimeOffset FocusEndedAt { get; } = focusEndedAt;
    public string ProjectName { get; } = projectName;
    public IReadOnlyList<string> Tasks { get; } = Array.AsReadOnly(tasks.ToArray());
    public SessionStatus Status { get; } = Classify(focusDuration, focusTargetDuration, cancelTime);
    public bool ShouldPersist => Status != SessionStatus.NotSaved;
    public string StatusText => Status switch
    {
        SessionStatus.NotSaved => "not saved",
        SessionStatus.NotFinished => "not finish",
        SessionStatus.Completed => "selesai",
        SessionStatus.HyperCompleted => "hyper selesai",
        _ => throw new InvalidOperationException($"Unknown session status: {Status}.")
    };

    public static SessionStatus Classify(
        TimeSpan focusDuration,
        TimeSpan focusTargetDuration,
        TimeSpan cancelTime)
    {
        if (focusDuration < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(focusDuration), "Focus duration cannot be negative.");
        }

        if (focusTargetDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(focusTargetDuration), "Duration must be greater than zero.");
        }

        if (cancelTime < TimeSpan.Zero || cancelTime > focusTargetDuration)
        {
            throw new ArgumentOutOfRangeException(
                nameof(cancelTime),
                "Cancel time must be between zero and the focus target duration.");
        }

        if (focusDuration <= cancelTime)
        {
            return SessionStatus.NotSaved;
        }

        if (focusDuration < focusTargetDuration)
        {
            return SessionStatus.NotFinished;
        }

        return focusDuration == focusTargetDuration ? SessionStatus.Completed : SessionStatus.HyperCompleted;
    }
}

public sealed class SessionTimer : IDisposable
{
    private static readonly TimeSpan DefaultFocusDuration = TimeSpan.FromMinutes(25);
    private static readonly TimeSpan DefaultBreakDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan DefaultCancelWindow = TimeSpan.FromMinutes(5);

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private long _phaseEndsAtTimestamp;
    private long _focusStartedAtTimestamp;
    private long _breakStartedAtTimestamp;
    private DateTimeOffset _sessionStartedAt;
    private DateTimeOffset _breakStartedAt;
    private string _projectName = "tanpa project";
    private string[] _tasks = [];
    private TimeSpan _focusDuration;
    private TimeSpan _focusTripleDuration;
    private TimeSpan _focusedBeforeCurrentPhase;
    private TimeSpan _cancelWindowDuration;
    private TimeSpan _breakDuration;
    private TimeSpan _nextFocusNotification;

    public event EventHandler? Updated;
    public event EventHandler<SessionEndedEventArgs>? SessionEnded;
    public event EventHandler<FocusMilestoneEventArgs>? FocusMilestoneReached;
    public event EventHandler? FocusEnded;
    public event EventHandler? BreakEnded;

    public SessionState State { get; private set; } = SessionState.Idle;

    public TimeSpan FocusElapsed
    {
        get
        {
            if (State == SessionState.Idle)
            {
                return TimeSpan.Zero;
            }

            if (State == SessionState.Break)
            {
                return _focusedBeforeCurrentPhase;
            }

            TimeSpan currentPhaseElapsed = FromTimestampTicks(
                Stopwatch.GetTimestamp() - _focusStartedAtTimestamp);

            if (State == SessionState.Focus && currentPhaseElapsed > _focusDuration)
            {
                currentPhaseElapsed = _focusDuration;
            }

            return _focusedBeforeCurrentPhase + currentPhaseElapsed;
        }
    }

    public bool CanCancel =>
        State == SessionState.Focus && FocusElapsed <= _cancelWindowDuration;

    public void SetProjectName(string? projectName)
    {
        _projectName = string.IsNullOrWhiteSpace(projectName)
            ? "tanpa project"
            : projectName.Trim();
    }

    public void SetTasks(IEnumerable<string> tasks)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        _tasks = tasks.ToArray();
    }

    public TimeSpan Remaining
    {
        get
        {
            if (State == SessionState.Idle)
            {
                return TimeSpan.Zero;
            }

            long remainingTicks = _phaseEndsAtTimestamp - Stopwatch.GetTimestamp();
            return remainingTicks <= 0
                ? TimeSpan.Zero
                : TimeSpan.FromSeconds((double)remainingTicks / Stopwatch.Frequency);
        }
    }

    public SessionTimer()
    {
        _timer.Tick += Timer_Tick;
    }

    public void Start()
    {
        Start(DefaultFocusDuration, DefaultBreakDuration);
    }

    public void Start(TimeSpan focusDuration, TimeSpan breakDuration, TimeSpan? cancelWindowDuration = null)
    {
        if (State != SessionState.Idle)
        {
            throw new InvalidOperationException("A session timer is already running.");
        }

        if (focusDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(focusDuration), "Duration must be greater than zero.");
        }

        if (breakDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(breakDuration), "Duration must be greater than zero.");
        }

        TimeSpan effectiveCancelWindow = cancelWindowDuration ??
            (focusDuration < DefaultCancelWindow ? focusDuration : DefaultCancelWindow);
        if (effectiveCancelWindow < TimeSpan.Zero || effectiveCancelWindow > focusDuration)
        {
            throw new ArgumentOutOfRangeException(
                nameof(cancelWindowDuration),
                "The cancel window must be between zero and the focus duration.");
        }

        _focusDuration = focusDuration;
        _focusTripleDuration = TimeSpan.FromTicks(checked(focusDuration.Ticks * 3));
        _focusedBeforeCurrentPhase = TimeSpan.Zero;
        _cancelWindowDuration = effectiveCancelWindow;
        _breakDuration = breakDuration;
        _nextFocusNotification = focusDuration;
        _sessionStartedAt = DateTimeOffset.Now;
        _focusStartedAtTimestamp = Stopwatch.GetTimestamp();
        _breakStartedAtTimestamp = 0;
        _breakStartedAt = default;
        _phaseEndsAtTimestamp = _focusStartedAtTimestamp + ToTimestampTicks(focusDuration);
        TransitionTo(SessionState.Focus);
        ApplicationLogger.Information(
            "Focus session started",
            $"focus={SessionDurationFormatter.Format(focusDuration)}; " +
            $"break={SessionDurationFormatter.Format(breakDuration)}; " +
            $"cancelTime={SessionDurationFormatter.Format(effectiveCancelWindow)}.");
        _timer.Start();
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void Cancel()
    {
        if (!CanCancel)
        {
            throw new InvalidOperationException("The session can only be cancelled during the cancel window.");
        }

        NotifyFocusMilestones(Stopwatch.GetTimestamp());
        TimeSpan focusDuration = FocusElapsed;
        _timer.Stop();
        TransitionTo(SessionState.Idle);
        _phaseEndsAtTimestamp = 0;
        _focusStartedAtTimestamp = 0;
        _breakStartedAtTimestamp = 0;
        _sessionStartedAt = default;
        _breakStartedAt = default;
        _focusedBeforeCurrentPhase = TimeSpan.Zero;
        ApplicationLogger.Information(
            "Session cancelled",
            $"Cancelled after {SessionDurationFormatter.Format(focusDuration)} focus.");
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void MoreTime()
    {
        if (State != SessionState.Break)
        {
            throw new InvalidOperationException("More Time is only available during a break.");
        }

        long nowTimestamp = Stopwatch.GetTimestamp();
        AdvanceState(nowTimestamp);
        if (State != SessionState.Break)
        {
            throw new InvalidOperationException("The break has already ended.");
        }

        TimeSpan breakElapsed = FromTimestampTicks(nowTimestamp - _breakStartedAtTimestamp);
        _focusedBeforeCurrentPhase += breakElapsed;
        _focusStartedAtTimestamp = nowTimestamp;
        _breakStartedAtTimestamp = 0;
        _breakStartedAt = default;
        _phaseEndsAtTimestamp = 0;
        TransitionTo(SessionState.Hyper);
        ApplicationLogger.Information(
            "More Time selected",
            $"Break time counted as focus: {SessionDurationFormatter.Format(breakElapsed)}.");
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void TakeBreak()
    {
        if (State != SessionState.Hyper)
        {
            throw new InvalidOperationException("A break can only be started during hyper focus.");
        }

        long nowTimestamp = Stopwatch.GetTimestamp();
        NotifyFocusMilestones(nowTimestamp);
        _focusedBeforeCurrentPhase = FocusElapsed;
        _focusStartedAtTimestamp = 0;
        _breakStartedAtTimestamp = nowTimestamp;
        _breakStartedAt = DateTimeOffset.Now;
        _phaseEndsAtTimestamp = nowTimestamp + ToTimestampTicks(_breakDuration);
        TransitionTo(SessionState.Break);
        ApplicationLogger.Information("Break started", "A break started during hyper focus.");
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void EndNow()
    {
        if (State == SessionState.Idle)
        {
            throw new InvalidOperationException("There is no active session to end.");
        }

        NotifyFocusMilestones(Stopwatch.GetTimestamp());
        TimeSpan focusDuration = FocusElapsed;
        DateTimeOffset focusEndedAt = State == SessionState.Break
            ? _breakStartedAt
            : DateTimeOffset.Now;
        FinishSession(focusDuration, focusEndedAt);
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Tick -= Timer_Tick;
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        AdvanceState(Stopwatch.GetTimestamp());
        Updated?.Invoke(this, EventArgs.Empty);
    }

    private void AdvanceState(long nowTimestamp)
    {
        NotifyFocusMilestones(nowTimestamp);

        // Keep phase boundaries independent of delayed UI timer ticks.
        while (State is SessionState.Focus or SessionState.Break &&
               nowTimestamp >= _phaseEndsAtTimestamp)
        {
            if (State == SessionState.Focus)
            {
                _focusedBeforeCurrentPhase = _focusDuration;
                _breakStartedAtTimestamp = _phaseEndsAtTimestamp;
                _breakStartedAt = _sessionStartedAt + _focusDuration;
                TransitionTo(SessionState.Break);
                FocusEnded?.Invoke(this, EventArgs.Empty);
                _phaseEndsAtTimestamp += ToTimestampTicks(_breakDuration);
            }
            else
            {
                BreakEnded?.Invoke(this, EventArgs.Empty);
                FinishSession(_focusedBeforeCurrentPhase, _breakStartedAt);
            }
        }
    }

    private void NotifyFocusMilestones(long nowTimestamp)
    {
        if (State is not (SessionState.Focus or SessionState.Hyper))
        {
            return;
        }

        TimeSpan elapsed = _focusedBeforeCurrentPhase +
            FromTimestampTicks(nowTimestamp - _focusStartedAtTimestamp);
        if (State == SessionState.Focus && elapsed > _focusDuration)
        {
            elapsed = _focusDuration;
        }

        while (_nextFocusNotification <= elapsed)
        {
            if (State != SessionState.Focus || _nextFocusNotification != _focusDuration)
            {
                FocusMilestoneReached?.Invoke(
                    this,
                    new FocusMilestoneEventArgs(
                        _nextFocusNotification,
                        isSpecial: _nextFocusNotification >= _focusTripleDuration));
            }

            _nextFocusNotification += _focusDuration;
        }
    }

    private void FinishSession(TimeSpan focusDuration, DateTimeOffset focusEndedAt)
    {
        var result = new SessionEndedEventArgs(
            focusDuration,
            _focusDuration,
            _cancelWindowDuration,
            _sessionStartedAt,
            focusEndedAt,
            _projectName,
            _tasks);
        _timer.Stop();
        TransitionTo(SessionState.Idle);
        _phaseEndsAtTimestamp = 0;
        _focusStartedAtTimestamp = 0;
        _breakStartedAtTimestamp = 0;
        _sessionStartedAt = default;
        _breakStartedAt = default;

        ApplicationLogger.Information(
            "Session ended",
            $"status={result.StatusText}; focus={result.FocusDurationText} " +
            $"({result.FocusDurationSeconds}s); project={result.ProjectName}; " +
            $"taskCount={result.Tasks.Count}; startedAt={result.StartedAt}; " +
            $"focusEndedAt={result.FocusEndedAt}; shouldPersist={result.ShouldPersist}.");

        SessionEnded?.Invoke(this, result);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    private void TransitionTo(SessionState nextState)
    {
        SessionState previousState = State;
        State = nextState;

        ApplicationLogger.Information(
            $"Session state: {nextState.ToString().ToUpperInvariant()}",
            $"Changed from {previousState.ToString().ToUpperInvariant()} " +
            $"to {nextState.ToString().ToUpperInvariant()}.");
    }

    private static long ToTimestampTicks(TimeSpan duration) =>
        (long)Math.Ceiling(duration.TotalSeconds * Stopwatch.Frequency);

    private static TimeSpan FromTimestampTicks(long timestampTicks) =>
        TimeSpan.FromSeconds((double)timestampTicks / Stopwatch.Frequency);
}
