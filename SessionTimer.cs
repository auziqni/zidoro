using System.Diagnostics;
using System.Windows.Threading;
using Serilog;

namespace zidoro;

public enum SessionState
{
    Idle,
    Focus,
    Break,
    Hyper
}

public sealed class SessionEndedEventArgs(TimeSpan focusDuration) : EventArgs
{
    public TimeSpan FocusDuration { get; } = focusDuration;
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
    private TimeSpan _focusDuration;
    private TimeSpan _focusedBeforeCurrentPhase;
    private TimeSpan _cancelWindowDuration;
    private TimeSpan _breakDuration;

    public event EventHandler? Updated;
    public event EventHandler<SessionEndedEventArgs>? SessionEnded;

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
        _focusedBeforeCurrentPhase = TimeSpan.Zero;
        _cancelWindowDuration = effectiveCancelWindow;
        _breakDuration = breakDuration;
        _focusStartedAtTimestamp = Stopwatch.GetTimestamp();
        _breakStartedAtTimestamp = 0;
        _phaseEndsAtTimestamp = _focusStartedAtTimestamp + ToTimestampTicks(focusDuration);
        TransitionTo(SessionState.Focus);
        Log.Information(
            "Session timer started with focus duration {FocusDuration}, break duration {BreakDuration}, and cancel window {CancelWindowDuration}",
            focusDuration,
            breakDuration,
            effectiveCancelWindow);
        _timer.Start();
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void Cancel()
    {
        if (!CanCancel)
        {
            throw new InvalidOperationException("The session can only be cancelled during the cancel window.");
        }

        TimeSpan focusDuration = FocusElapsed;
        _timer.Stop();
        TransitionTo(SessionState.Idle);
        _phaseEndsAtTimestamp = 0;
        _focusStartedAtTimestamp = 0;
        _breakStartedAtTimestamp = 0;
        _focusedBeforeCurrentPhase = TimeSpan.Zero;
        Log.Information("Session cancelled after {FocusDuration}", focusDuration);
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
        _phaseEndsAtTimestamp = 0;
        TransitionTo(SessionState.Hyper);
        Log.Information("More Time selected; break time counted as focus: {BreakDuration}", breakElapsed);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void TakeBreak()
    {
        if (State != SessionState.Hyper)
        {
            throw new InvalidOperationException("A break can only be started during hyper focus.");
        }

        long nowTimestamp = Stopwatch.GetTimestamp();
        _focusedBeforeCurrentPhase = FocusElapsed;
        _focusStartedAtTimestamp = 0;
        _breakStartedAtTimestamp = nowTimestamp;
        _phaseEndsAtTimestamp = nowTimestamp + ToTimestampTicks(_breakDuration);
        TransitionTo(SessionState.Break);
        Log.Information("Break started during hyper focus");
        Updated?.Invoke(this, EventArgs.Empty);
    }

    public void EndNow()
    {
        if (State == SessionState.Idle)
        {
            throw new InvalidOperationException("There is no active session to end.");
        }

        TimeSpan focusDuration = FocusElapsed;
        FinishSession(focusDuration);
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
        // Keep phase boundaries independent of delayed UI timer ticks.
        while (State is SessionState.Focus or SessionState.Break &&
               nowTimestamp >= _phaseEndsAtTimestamp)
        {
            if (State == SessionState.Focus)
            {
                _focusedBeforeCurrentPhase = _focusDuration;
                _breakStartedAtTimestamp = _phaseEndsAtTimestamp;
                TransitionTo(SessionState.Break);
                _phaseEndsAtTimestamp += ToTimestampTicks(_breakDuration);
            }
            else
            {
                FinishSession(_focusedBeforeCurrentPhase);
            }
        }
    }

    private void FinishSession(TimeSpan focusDuration)
    {
        _timer.Stop();
        TransitionTo(SessionState.Idle);
        _phaseEndsAtTimestamp = 0;
        _focusStartedAtTimestamp = 0;
        _breakStartedAtTimestamp = 0;
        Log.Information("Session ended with focus duration {FocusDuration}", focusDuration);
        SessionEnded?.Invoke(this, new SessionEndedEventArgs(focusDuration));
        Updated?.Invoke(this, EventArgs.Empty);
    }

    private void TransitionTo(SessionState nextState)
    {
        SessionState previousState = State;
        State = nextState;

        Log.Information(
            "Session state changed from {PreviousState} to {CurrentState}",
            previousState.ToString().ToUpperInvariant(),
            nextState.ToString().ToUpperInvariant());
    }

    private static long ToTimestampTicks(TimeSpan duration) =>
        (long)Math.Ceiling(duration.TotalSeconds * Stopwatch.Frequency);

    private static TimeSpan FromTimestampTicks(long timestampTicks) =>
        TimeSpan.FromSeconds((double)timestampTicks / Stopwatch.Frequency);
}
