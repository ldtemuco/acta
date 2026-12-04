public class Header
{
    public string City => "Temuco";

    public DateOnly Date { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public override string ToString()
    {
        return $"{City} – {Date:dd/MM/yyyy}";
    }
}