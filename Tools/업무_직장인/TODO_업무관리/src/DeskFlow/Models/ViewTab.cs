using System.Text.Json.Serialization;
using DeskFlow.Services;

namespace DeskFlow.Models;

public enum TaskViewKind
{
    Dashboard,
    Calendar,
    List,
    Board
}

public sealed class ViewTab
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "새 보기";
    public TaskViewKind Kind { get; set; } = TaskViewKind.List;
    [JsonConverter(typeof(StatusIdJsonConverter))]
    public string? StatusFilter { get; set; }
    public string? TypeFilter { get; set; }
    public string? LabelFilter { get; set; }
    public string DueFilter { get; set; } = "전체";
    public bool UseGlobalFilters { get; set; } = true;
}
