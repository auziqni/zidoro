namespace zidoro;

public sealed record SessionHistoryRecord(
    Guid Id,
    DateOnly Date,
    TimeOnly StartedAt,
    TimeOnly EndedAt,
    int FocusSeconds,
    string Status,
    string Project,
    IReadOnlyList<string> Tasks)
{
    public string DateDisplay => Date.ToString("yyyy-MM-dd");
    public string StartedDisplay => StartedAt.ToString("HH:mm:ss");
    public string EndedDisplay => EndedAt.ToString("HH:mm:ss");
    public string DurationDisplay => SessionDurationFormatter.Format(TimeSpan.FromSeconds(FocusSeconds));
    public string TasksDisplay => string.Join(Environment.NewLine, Tasks);
}

public sealed record ProjectFocusSummary(string Project, long FocusSeconds);

public sealed record DailySummary(
    long TotalFocusSeconds,
    long SessionCount,
    IReadOnlyList<ProjectFocusSummary> Projects);

public sealed record DatabaseResult<T>(bool Succeeded, T? Value);
