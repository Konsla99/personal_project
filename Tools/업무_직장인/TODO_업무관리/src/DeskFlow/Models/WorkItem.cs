using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using System.Windows.Media;
using DeskFlow.Services;

namespace DeskFlow.Models;

public sealed class WorkItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    [JsonConverter(typeof(StatusIdJsonConverter))]
    public string Status { get; set; } = WorkStatus.NotStarted;
    public string Type { get; set; } = "업무";
    public DateTime? StartDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime ModifiedAt { get; set; } = DateTime.Now;
    public DateTime? CompletedAt { get; set; }
    public Guid? ParentId { get; set; }
    public ObservableCollection<string> Labels { get; set; } = [];
    public ObservableCollection<DeadlinePhase> DeadlinePhases { get; set; } = [];
    public ObservableCollection<TaskReference> References { get; set; } = [];

    [JsonIgnore]
    public ObservableCollection<WorkItem> Children { get; } = [];

    [JsonIgnore]
    public ObservableCollection<TaskLabel> LabelBadges { get; } = [];

    [JsonIgnore]
    public TaskStatusDefinition? StatusDefinition { get; private set; }

    [JsonIgnore]
    public bool IsCompleted => StatusDefinition?.IsCompleted ?? Status == WorkStatus.Completed;

    [JsonIgnore]
    public Brush StatusColorBrush => StatusDefinition?.ColorBrush
        ?? new SolidColorBrush(Color.FromRgb(100, 116, 139));

    [JsonIgnore]
    public string StatusLabel
    {
        get
        {
            var name = StatusDefinition is not null
                ? LocalizationService.GetStatusDisplayName(StatusDefinition)
                : Status switch
            {
                WorkStatus.NotStarted => LocalizationService.Get("Status_NotStarted"),
                WorkStatus.InProgress => LocalizationService.Get("Status_InProgress"),
                WorkStatus.Waiting => LocalizationService.Get("Status_Waiting"),
                WorkStatus.Completed => LocalizationService.Get("Status_Completed"),
                _ => LocalizationService.Get("Status_NotStarted")
            };

            return IsCompleted && CompletedAt is DateTime completedAt
                ? $"{name} · {completedAt:yyyy-MM-dd}"
                : name;
        }
    }

    [JsonIgnore]
    public string TypeDisplay => LocalizationService.GetWorkTypeDisplayName(Type);

    [JsonIgnore]
    public string DueLabel => DueDate?.ToString("yyyy-MM-dd") ?? LocalizationService.GetText("기한 없음");

    [JsonIgnore]
    public bool IsOverdueToday => IsOverdue(DateOnly.FromDateTime(DateTime.Today));

    [JsonIgnore]
    public string ProgressLabel => Children.Count == 0
        ? StatusLabel
        : LocalizationService.Format(
            "L_0_1_하위_업무_완료",
            Children.Count(child => child.IsCompleted),
            Children.Count);

    public bool IsOverdue(DateOnly today) =>
        !IsCompleted && DueDate is DateTime dueDate && DateOnly.FromDateTime(dueDate) < today;

    public void BindStatusDefinition(IEnumerable<TaskStatusDefinition> statuses) =>
        StatusDefinition = statuses.FirstOrDefault(status =>
            string.Equals(status.Id, Status, StringComparison.OrdinalIgnoreCase));

    public WorkItem Copy() => new()
    {
        Id = Id,
        Title = Title,
        Detail = Detail,
        Status = Status,
        Type = Type,
        StartDate = StartDate,
        DueDate = DueDate,
        ModifiedAt = ModifiedAt,
        CompletedAt = CompletedAt,
        ParentId = ParentId,
        Labels = new ObservableCollection<string>(Labels),
        DeadlinePhases = new ObservableCollection<DeadlinePhase>(DeadlinePhases.Select(phase => phase.Copy())),
        References = new ObservableCollection<TaskReference>(References.Select(reference => reference.Copy()))
    };
}
