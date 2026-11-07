using DeskFlow.Models;

namespace DeskFlow.Views;

public interface ITaskView
{
    WorkItem? SelectedItem { get; }
    IReadOnlySet<Guid> ExpandedItemIds { get; }
    event Action? SelectionChanged;
    void SetSelectedItem(Guid? itemId);
    void SetItems(
        IReadOnlyCollection<WorkItem> allItems,
        IReadOnlyCollection<WorkItem> filteredItems,
        IReadOnlyList<TaskStatusDefinition> statuses,
        int displayDepth);
}
