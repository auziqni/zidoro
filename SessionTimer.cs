using System.Diagnostics;
using System.Windows.Threading;
using Serilog;

namespace zidoro;

public enum SessionState
{
    Idle,
    Focus,
    Break
}

public sealed class SessionTimer : IDisposable
{
    private static readonly TimeSpan DefaultFocusDuration = TimeSpan.FromMinutes(25);
    private static readonly TimeSpan DefaultBreakDuration = TimeSpan.FromMinutes(5);

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private long _phaseEndsAtTimestamp;
    private TimeSpan _breakDuration;

    public event EventHandler? Updated;

    public SessionState State { get; private set; } = SessionState.Idle;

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

    public void Start(TimeSpan focusDuration, TimeSpan breakDuration)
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

        _breakDuration = breakDuration;
        _phaseEndsAtTimestamp = Stopwatch.GetTimestamp() + ToTimestampTicks(focusDuration);
        TransitionTo(SessionState.Focus);
        Log.Information(
            "Session timer started with focus duration {FocusDuration} and break duration {BreakDuration}",
            focusDuration,
            breakDuration);
        _timer.Start();
        Updated?.Invoke(this, EventArgs.Empty);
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
        while (State != SessionState.Idle && nowTimestamp >= _phaseEndsAtTimestamp)
        {
            if (State == SessionState.Focus)
            {
                TransitionTo(SessionState.Break);
                _phaseEndsAtTimestamp += ToTimestampTicks(_breakDuration);
            }
            else
            {
                TransitionTo(SessionState.Idle);
                _phaseEndsAtTimestamp = 0;
                _timer.Stop();
            }
        }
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
}
