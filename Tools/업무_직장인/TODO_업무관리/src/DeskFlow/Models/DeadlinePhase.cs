namespace DeskFlow.Models;

public sealed class DeadlinePhase
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today;
    public string Color { get; set; } = "#35A66F";

    public DeadlinePhase Copy() => new()
    {
        Id = Id,
        Name = Name,
        StartDate = StartDate,
        EndDate = EndDate,
        Color = Color
    };
}
