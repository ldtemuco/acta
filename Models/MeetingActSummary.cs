namespace ACTA.Models;

public sealed class MeetingActSummary
{
    public long Id { get; init; }

    public string Code { get; init; } = string.Empty;

    public DateOnly Date { get; init; }

    public TimeOnly StartTime { get; init; }

    public TimeOnly EndTime { get; init; }

    public string Motives { get; init; } = string.Empty;

    public int ParticipantCount { get; init; }
}