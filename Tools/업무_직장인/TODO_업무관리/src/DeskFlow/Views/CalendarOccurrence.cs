using System.Windows.Media;
using DeskFlow.Models;

namespace DeskFlow.Views;

public sealed class CalendarOccurrence
{
    public WorkItem WorkItem { get; init; } = new();
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
    public int StartColumn { get; init; }
    public int ColumnSpan { get; init; }
    public int Lane { get; init; }
    public string ParentPath { get; init; } = string.Empty;
    public IReadOnlyList<string?> DayPhaseColors { get; init; } = [];
    public string Title => WorkItem.Title;
    public string Type => WorkItem.TypeDisplay;
    public string StatusLabel => WorkItem.StatusLabel;
    public Brush StatusColorBrush => WorkItem.StatusColorBrush;
    public string LabelsText => string.Join(", ", WorkItem.Labels);
    public bool IsOverdue => WorkItem.IsOverdueToday;
}
