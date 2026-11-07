using System.Collections.ObjectModel;

namespace DeskFlow.Models;

public sealed class WorkspaceData
{
    public int SchemaVersion { get; set; } = 1;
    public int SubtaskDisplayDepth { get; set; } = 0;
    public ObservableCollection<WorkItem> WorkItems { get; set; } = [];
    public ObservableCollection<string> WorkTypes { get; set; } = ["업무", "회의", "문서작성", "검토", "학습", "개인 프로젝트"];
    public ObservableCollection<TaskLabel> Labels { get; set; } = [];
    public ObservableCollection<ViewTab> ViewTabs { get; set; } = [];
    public ObservableCollection<TaskStatusDefinition> Statuses { get; set; } = TaskStatusDefinition.CreateDefaults();

    public WorkspaceData Copy() => new()
    {
        SchemaVersion = SchemaVersion,
        SubtaskDisplayDepth = SubtaskDisplayDepth,
        WorkItems = new ObservableCollection<WorkItem>(WorkItems.Select(item => item.Copy())),
        WorkTypes = new ObservableCollection<string>(WorkTypes),
        Labels = new ObservableCollection<TaskLabel>(Labels.Select(label => new TaskLabel
        {
            Id = label.Id,
            Name = label.Name,
            Color = label.Color
        })),
        ViewTabs = new ObservableCollection<ViewTab>(ViewTabs.Select(tab => new ViewTab
        {
            Id = tab.Id,
            Name = tab.Name,
            Kind = tab.Kind,
            StatusFilter = tab.StatusFilter,
            TypeFilter = tab.TypeFilter,
            LabelFilter = tab.LabelFilter,
            DueFilter = tab.DueFilter,
            UseGlobalFilters = tab.UseGlobalFilters
        })),
        Statuses = new ObservableCollection<TaskStatusDefinition>(Statuses.Select(status => status.Copy()))
    };

    public void BindStatusDefinitions()
    {
        NormalizeSubtaskDisplayDepth();

        if (Statuses is null || Statuses.Count == 0)
            Statuses = TaskStatusDefinition.CreateDefaults();

        var fallback = Statuses.FirstOrDefault(status => status.Id == WorkStatus.NotStarted) ?? Statuses.First();
        foreach (var item in WorkItems)
        {
            var definition = Statuses.FirstOrDefault(status =>
                string.Equals(status.Id, item.Status, StringComparison.OrdinalIgnoreCase));
            if (definition is null)
            {
                item.Status = fallback.Id;
                definition = fallback;
            }
            item.BindStatusDefinition(Statuses);
        }

        foreach (var tab in ViewTabs)
        {
            if (tab.StatusFilter is not null && Statuses.All(status =>
                    !string.Equals(status.Id, tab.StatusFilter, StringComparison.OrdinalIgnoreCase)))
                tab.StatusFilter = null;
        }
    }

    public void NormalizeSubtaskDisplayDepth()
    {
        if (SubtaskDisplayDepth is not (0 or 1 or 2 or -1))
            SubtaskDisplayDepth = 0;
    }
}
