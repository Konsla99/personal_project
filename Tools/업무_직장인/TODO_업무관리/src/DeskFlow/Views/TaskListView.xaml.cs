using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.ComponentModel;
using DeskFlow.Controls;
using DeskFlow.Models;
using DeskFlow.Services;

namespace DeskFlow.Views;

public partial class TaskListView : UserControl, ITaskView
{
    private readonly HashSet<Guid> _expandedItemIds = [];
    private bool _restoringSelection;
    private ScrollViewer? _taskTreeScrollViewer;

    public WorkItem? SelectedItem => (TaskTree.SelectedItem as WorkItemViewNode)?.Item;
    public IReadOnlySet<Guid> ExpandedItemIds => _expandedItemIds;
    public event Action? SelectionChanged;

    public TaskListView()
    {
        InitializeComponent();
        TaskTree.Loaded += TaskTree_Loaded;
        TaskTree.PreviewMouseWheel += TaskTree_PreviewMouseWheel;
    }

    private void TaskTree_Loaded(object sender, RoutedEventArgs e)
    {
        TaskTree.ApplyTemplate();
        _taskTreeScrollViewer = MouseWheelSpeedRouter.FindDescendantScrollViewer(TaskTree);
    }

    private void TaskTree_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_taskTreeScrollViewer is { } scrollViewer)
            MouseWheelSpeedRouter.ApplyMultiplierAndHandle(e, 2, scrollViewer);
    }

    public void SetItems(
        IReadOnlyCollection<WorkItem> allItems,
        IReadOnlyCollection<WorkItem> filteredItems,
        IReadOnlyList<TaskStatusDefinition> statuses,
        int displayDepth)
    {
        var selectedId = SelectedItem?.Id;
        var roots = WorkItemHierarchyService.BuildViewTree(allItems, filteredItems, displayDepth, _expandedItemIds);
        SubscribeToExpansionChanges(roots);
        if (selectedId is Guid id && FindNode(roots, id) is { } selected)
            selected.IsSelected = true;
        TaskTree.ItemsSource = roots;
    }

    public void SetSelectedItem(Guid? itemId)
    {
        var nodes = TaskTree.ItemsSource as IEnumerable<WorkItemViewNode> ?? [];
        var selected = itemId is Guid id ? FindNode(nodes, id) : null;
        if (itemId is not null && selected is null)
            return;

        _restoringSelection = true;
        if (TaskTree.SelectedItem is WorkItemViewNode current)
            current.IsSelected = false;
        if (selected is not null)
            selected.IsSelected = true;
        _restoringSelection = false;
    }

    private static WorkItemViewNode? FindNode(IEnumerable<WorkItemViewNode> nodes, Guid id)
    {
        foreach (var node in nodes)
        {
            if (node.Item.Id == id)
                return node;

            var child = FindNode(node.Children, id);
            if (child is not null)
                return child;
        }

        return null;
    }

    private void SubscribeToExpansionChanges(IEnumerable<WorkItemViewNode> nodes)
    {
        foreach (var node in nodes)
        {
            node.PropertyChanged += Node_PropertyChanged;
            SubscribeToExpansionChanges(node.Children);
        }
    }

    private void Node_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not WorkItemViewNode node || e.PropertyName != nameof(WorkItemViewNode.IsExpanded))
            return;

        if (node.IsExpanded)
            _expandedItemIds.Add(node.Item.Id);
        else
            _expandedItemIds.Remove(node.Item.Id);
    }

    private void TaskTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (!_restoringSelection)
            SelectionChanged?.Invoke();
    }
}
