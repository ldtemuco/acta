namespace ACTA.Models;

public class MeetingAct
{
    public string Code { get; set; } = string.Empty;

    public Header Header { get; set; } = new();

    public List<Participant> Participants { get; set; } = [];

    public string Motives { get; set; } = string.Empty;

    public string Agreements { get; set; } = string.Empty;

    public string Commitments { get; set; } = string.Empty;

    public string Observations { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? UpdatedAt { get; set; }

}