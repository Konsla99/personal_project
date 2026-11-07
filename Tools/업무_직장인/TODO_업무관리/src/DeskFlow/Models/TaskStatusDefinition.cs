using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using System.Windows.Media;
using DeskFlow.Services;

namespace DeskFlow.Models;

public sealed class TaskStatusDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#4968E8";
    public bool IsCompleted { get; set; }

    [JsonIgnore]
    public string DisplayName => LocalizationService.GetStatusDisplayName(this);

    [JsonIgnore]
    public Brush ColorBrush
    {
        get
        {
            try
            {
                if (ColorConverter.ConvertFromString(Color) is Color color)
                    return new SolidColorBrush(color);
            }
            catch (FormatException)
            {
            }

            return new SolidColorBrush(Colors.SlateBlue);
        }
    }

    public TaskStatusDefinition Copy() => new()
    {
        Id = Id,
        Name = Name,
        Color = Color,
        IsCompleted = IsCompleted
    };

    public static ObservableCollection<TaskStatusDefinition> CreateDefaults() =>
    [
        new() { Id = WorkStatus.NotStarted, Name = "미착수", Color = "#64748B" },
        new() { Id = WorkStatus.InProgress, Name = "진행 중", Color = "#4968E8" },
        new() { Id = WorkStatus.Waiting, Name = "대기", Color = "#D97706" },
        new() { Id = WorkStatus.Completed, Name = "완료", Color = "#35A66F", IsCompleted = true }
    ];
}
