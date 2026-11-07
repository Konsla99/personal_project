using System.Windows;
using System.Windows.Controls;
using System.ComponentModel;
using DeskFlow.Models;
using DeskFlow.Services;

namespace DeskFlow.Views;

public partial class DashboardView : UserControl, ITaskView
{
    private readonly HashSet<Guid> _expandedItemIds = [];
    private bool _restoringSelection;

    public WorkItem? SelectedItem => (RecentTree.SelectedItem as WorkItemViewNode)?.Item;
    public IReadOnlySet<Guid> ExpandedItemIds => _expandedItemIds;
    public event Action? SelectionChanged;

    public DashboardView() => InitializeComponent();

    public void SetItems(
        IReadOnlyCollection<WorkItem> allItems,
        IReadOnlyCollection<WorkItem> filteredItems,
        IReadOnlyList<TaskStatusDefinition> statuses,
        int displayDepth)
    {
        var selectedId = SelectedItem?.Id;
        var eligible = WorkItemHierarchyService.GetDepthEligibleItems(allItems, filteredItems, displayDepth);
        var today = DateTime.Today;
        var active = eligible.Where(item => !item.IsCompleted).ToList();
        TodayCountText.Text = active.Count(item => item.DueDate?.Date == today).ToString();
        UpcomingCountText.Text = active.Count(item => item.DueDate?.Date > today && item.DueDate?.Date <= today.AddDays(7)).ToString();
        OverdueCountText.Text = active.Count(item => item.IsOverdue(DateOnly.FromDateTime(today))).ToString();

        var recentItems = eligible.OrderByDescending(item => item.ModifiedAt).Take(8).ToList();
        var recentIds = recentItems.Select(item => item.Id).ToHashSet();
        var candidates = recentItems.ToList();
        var candidateIds = recentIds.ToHashSet();
        var byId = allItems.GroupBy(item => item.Id).ToDictionary(group => group.Key, group => group.First());

        foreach (var item in eligible)
        {
            if (recentIds.Contains(item.Id) || !HasRecentAncestor(item, recentIds, byId))
                continue;
            if (candidateIds.Add(item.Id))
                candidates.Add(item);
        }

        if (displayDepth == 0)
        {
            foreach (var item in filteredItems)
            {
                if (item.ParentId is Guid parentId && recentIds.Contains(parentId)
                    && candidateIds.Add(item.Id) && byId.TryGetValue(item.Id, out var canonical))
                    candidates.Add(canonical);
            }
        }

        var roots = WorkItemHierarchyService.BuildViewTree(allItems, candidates, displayDepth, _expandedItemIds);
        SubscribeToExpansionChanges(roots);
        if (selectedId is Guid id && FindNode(roots, id) is { } selected)
            selected.IsSelected = true;
        RecentTree.ItemsSource = roots;
    }

    public void SetSelectedItem(Guid? itemId)
    {
        var nodes = RecentTree.ItemsSource as IEnumerable<WorkItemViewNode> ?? [];
        var selected = itemId is Guid id ? FindNode(nodes, id) : null;
        if (itemId is not null && selected is null)
            return;

        _restoringSelection = true;
        if (RecentTree.SelectedItem is WorkItemViewNode current)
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

    private static bool HasRecentAncestor(
        WorkItem item,
        IReadOnlySet<Guid> recentIds,
        IReadOnlyDictionary<Guid, WorkItem> byId)
    {
        var visited = new HashSet<Guid> { item.Id };
        var parentId = item.ParentId;
        while (parentId is Guid id && visited.Add(id) && byId.TryGetValue(id, out var parent))
        {
            if (recentIds.Contains(id))
                return true;
            parentId = parent.ParentId;
        }

        return false;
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

    private void RecentTree_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (!_restoringSelection)
            SelectionChanged?.Invoke();
    }
}
