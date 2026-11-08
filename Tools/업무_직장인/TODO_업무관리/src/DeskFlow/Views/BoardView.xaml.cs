using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using DeskFlow.Models;
using DeskFlow.Services;

namespace DeskFlow.Views;

public sealed record BoardCard(WorkItemViewNode Node, string ParentPath, string DisplayStatusId)
{
    public string ParentPathDisplay => string.IsNullOrWhiteSpace(ParentPath)
        ? string.Empty
        : LocalizationService.FormatText("상위: {0}", ParentPath);
}

public partial class BoardView : UserControl, ITaskView
{
    private const string DragDataFormat = "DeskFlow.WorkItem";

    public sealed record StatusColumn(TaskStatusDefinition Status, IReadOnlyList<BoardCard> Items,
        Brush SurfaceBrush, Brush BorderBrush);

    private bool _updatingSelection;
    private bool _expanderPointerDown;
    private ListBox? _emptyAreaClickSource;
    private string? _emptyAreaStatusId;
    private Point _dragStartPoint;
    private WorkItem? _dragCandidate;
    private ListBox? _dragSource;
    private ListBox? _dropFeedbackList;
    private Border? _dropFeedbackCard;
    private readonly HashSet<Guid> _expandedItemIds = [];
    private IReadOnlyCollection<WorkItem> _allItems = [];
    private IReadOnlyCollection<WorkItem> _filteredItems = [];
    private IReadOnlyList<TaskStatusDefinition> _statuses = [];
    private int _displayDepth;
    private WorkItem? _selectedItem;

    public WorkItem? SelectedItem => _selectedItem;
    public IReadOnlySet<Guid> ExpandedItemIds => _expandedItemIds;
    public event Action? SelectionChanged;
    public event Action<WorkItem, string>? StatusChangeRequested;
    public event Action<WorkItem, WorkItem>? ParentChangeRequested;
    public event Action<WorkItem, string>? ParentRemovalRequested;
    public event Action<string>? AddWorkItemRequested;

    public BoardView()
    {
        InitializeComponent();
        Loaded += BoardView_Loaded;
    }

    private void BoardView_Loaded(object sender, RoutedEventArgs e)
    {
        _updatingSelection = true;
        StatusColumns.UpdateLayout();
        RestoreSelection();
        _updatingSelection = false;
    }

    public void SetItems(
        IReadOnlyCollection<WorkItem> allItems,
        IReadOnlyCollection<WorkItem> filteredItems,
        IReadOnlyList<TaskStatusDefinition> statuses,
        int displayDepth)
    {
        _allItems = allItems.ToList();
        _filteredItems = filteredItems.ToList();
        _statuses = statuses.ToList();
        _displayDepth = displayDepth;
        RefreshBoard();
    }

    public void SetSelectedItem(Guid? itemId)
    {
        var cards = StatusColumns.ItemsSource?.Cast<StatusColumn>()
            .SelectMany(column => column.Items)
            .ToList() ?? [];
        var selected = itemId is Guid id
            ? cards.FirstOrDefault(card => card.Node.Item.Id == id)?.Node.Item
            : null;
        if (itemId is not null && selected is null)
            return;

        _updatingSelection = true;
        _selectedItem = selected;
        RestoreSelection();
        _updatingSelection = false;
    }

    public void ExpandItem(Guid itemId) => _expandedItemIds.Add(itemId);

    private void RefreshBoard()
    {
        var selectedId = _selectedItem?.Id;
        _updatingSelection = true;
        var roots = WorkItemHierarchyService.BuildViewTree(_allItems, _filteredItems,
            _displayDepth, _expandedItemIds);
        SubscribeToExpansionChanges(roots);
        var visibleNodes = WorkItemHierarchyService.FlattenExpandedTree(roots);
        var parentPaths = WorkItemHierarchyService.GetParentPaths(
            visibleNodes.Select(node => node.Item).ToList(), _allItems);
        var displayStatusByItemId = new Dictionary<Guid, string>();
        var visibleCards = new List<BoardCard>(visibleNodes.Count);
        foreach (var node in visibleNodes)
        {
            // Preserve saved child statuses while displaying the expanded subtree under its parent's status.
            var displayStatusId = node.Depth > 0
                && node.Item.ParentId is Guid parentId
                && displayStatusByItemId.TryGetValue(parentId, out var inheritedStatusId)
                    ? inheritedStatusId
                    : node.Item.Status;
            displayStatusByItemId[node.Item.Id] = displayStatusId;
            visibleCards.Add(new BoardCard(
                node,
                parentPaths.GetValueOrDefault(node.Item.Id, string.Empty),
                displayStatusId));
        }

        StatusColumns.ItemsSource = _statuses.Select(status => new StatusColumn(
            status,
            visibleCards.Where(card => card.DisplayStatusId.Equals(status.Id, StringComparison.OrdinalIgnoreCase)).ToList(),
            CreateTintBrush(status.Color, 0.14),
            CreateTintBrush(status.Color, 0.32))).ToList();

        _selectedItem = selectedId is Guid id
            ? visibleCards.FirstOrDefault(card => card.Node.Item.Id == id)?.Node.Item
            : null;
        StatusColumns.UpdateLayout();
        RestoreSelection();
        _updatingSelection = false;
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
        RefreshBoard();
    }

    private void RestoreSelection()
    {
        var selectedId = _selectedItem?.Id;
        foreach (var list in FindVisualChildren<ListBox>(StatusColumns))
        {
            var selectedCard = selectedId is Guid id
                ? list.Items.OfType<BoardCard>().FirstOrDefault(card => card.Node.Item.Id == id)
                : null;
            list.SelectedItem = selectedCard;
        }
    }

    private void TaskList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingSelection || sender is not ListBox selectedList)
            return;

        if (_expanderPointerDown)
        {
            _updatingSelection = true;
            RestoreSelection();
            _updatingSelection = false;
            return;
        }

        _updatingSelection = true;
        foreach (var list in FindVisualChildren<ListBox>(StatusColumns))
        {
            if (!ReferenceEquals(list, selectedList))
                list.SelectedItem = null;
        }
        _selectedItem = (selectedList.SelectedItem as BoardCard)?.Node.Item;
        _updatingSelection = false;
        SelectionChanged?.Invoke();
    }

    private void TaskList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragCandidate = null;
        _dragSource = null;
        _expanderPointerDown = false;
        _emptyAreaClickSource = null;
        _emptyAreaStatusId = null;

        if (sender is not ListBox list || e.OriginalSource is not DependencyObject source)
            return;

        if (source is ToggleButton || FindVisualParent<ToggleButton>(source) is not null)
        {
            _expanderPointerDown = true;
            return;
        }

        if (ItemsControl.ContainerFromElement(list, source) is not ListBoxItem { DataContext: BoardCard card })
        {
            if (list.DataContext is StatusColumn column)
            {
                _emptyAreaClickSource = list;
                _emptyAreaStatusId = column.Status.Id;
            }
            return;
        }

        _dragCandidate = card.Node.Item;
        _dragSource = list;
        _dragStartPoint = e.GetPosition(list);
    }

    private void TaskList_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_dragCandidate is not WorkItem item || sender is not ListBox source
            || !ReferenceEquals(source, _dragSource) || e.LeftButton != MouseButtonState.Pressed)
            return;

        var current = e.GetPosition(source);
        if (Math.Abs(current.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(current.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        _dragCandidate = null;
        var data = new DataObject(DragDataFormat, item);
        DragDrop.DoDragDrop(source, data, DragDropEffects.Move);
    }

    private void TaskList_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        var addStatusId = _emptyAreaStatusId;
        var addFromSameEmptyArea = sender is ListBox list
            && ReferenceEquals(list, _emptyAreaClickSource)
            && e.OriginalSource is DependencyObject source
            && ItemsControl.ContainerFromElement(list, source) is null
            && list.DataContext is StatusColumn column
            && string.Equals(column.Status.Id, addStatusId, StringComparison.OrdinalIgnoreCase);

        _dragCandidate = null;
        _dragSource = null;
        _expanderPointerDown = false;
        _emptyAreaClickSource = null;
        _emptyAreaStatusId = null;

        if (addFromSameEmptyArea && addStatusId is not null)
            AddWorkItemRequested?.Invoke(addStatusId);
    }

    private void TaskList_DragOver(object sender, DragEventArgs e)
    {
        if (sender is not ListBox list || !e.Data.GetDataPresent(DragDataFormat)
            || e.Data.GetData(DragDataFormat) is not WorkItem item
            || list.DataContext is not StatusColumn target)
        {
            ClearDropFeedback();
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        var targetContainer = GetCardDropTarget(list, e);
        if (targetContainer?.DataContext is BoardCard targetCard)
        {
            if (WorkItemHierarchyService.CanReparent(_allItems, item.Id, targetCard.Node.Item.Id))
            {
                SetDropFeedback(list, targetContainer);
                e.Effects = DragDropEffects.Move;
            }
            else
            {
                ClearDropFeedback();
                e.Effects = DragDropEffects.None;
            }
        }
        else if (item.ParentId is not null
                 || !item.Status.Equals(target.Status.Id, StringComparison.OrdinalIgnoreCase))
        {
            SetDropFeedback(list, null);
            e.Effects = DragDropEffects.Move;
        }
        else
        {
            ClearDropFeedback();
            e.Effects = DragDropEffects.None;
        }

        e.Handled = true;
    }

    private void TaskList_DragLeave(object sender, DragEventArgs e)
        => ClearDropFeedback();

    private void TaskList_Drop(object sender, DragEventArgs e)
    {
        var moved = false;
        if (sender is ListBox list && list.DataContext is StatusColumn target
            && e.Data.GetDataPresent(DragDataFormat)
            && e.Data.GetData(DragDataFormat) is WorkItem item)
        {
            var targetContainer = GetCardDropTarget(list, e);
            if (targetContainer?.DataContext is BoardCard targetCard
                && WorkItemHierarchyService.CanReparent(_allItems, item.Id, targetCard.Node.Item.Id))
            {
                ParentChangeRequested?.Invoke(item, targetCard.Node.Item);
                moved = true;
            }
            else if (targetContainer is null && item.ParentId is not null)
            {
                ParentRemovalRequested?.Invoke(item, target.Status.Id);
                moved = true;
            }
            else if (targetContainer is null && item.ParentId is null
                     && !item.Status.Equals(target.Status.Id, StringComparison.OrdinalIgnoreCase))
            {
                StatusChangeRequested?.Invoke(item, target.Status.Id);
                moved = true;
            }
        }

        ClearDropFeedback();
        e.Effects = moved ? DragDropEffects.Move : DragDropEffects.None;
        e.Handled = true;
    }

    private static ListBoxItem? GetCardDropTarget(ListBox list, DragEventArgs e)
        => e.OriginalSource is DependencyObject source
            ? ItemsControl.ContainerFromElement(list, source) as ListBoxItem
            : null;

    private void SetDropFeedback(ListBox list, ListBoxItem? targetContainer)
    {
        var targetBorder = targetContainer is null
            ? null
            : FindVisualChildren<Border>(targetContainer).FirstOrDefault(border => border.Name == "TaskCard");
        if (ReferenceEquals(_dropFeedbackList, list)
            && ReferenceEquals(_dropFeedbackCard, targetBorder))
            return;

        ClearDropFeedback();
        _dropFeedbackList = list;
        _dropFeedbackCard = targetBorder;
        if (targetBorder is not null)
        {
            targetBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(73, 104, 232));
            targetBorder.BorderThickness = new Thickness(2);
            targetBorder.Background = new SolidColorBrush(Color.FromRgb(238, 243, 255));
        }
        else
        {
            list.Background = new SolidColorBrush(Color.FromArgb(90, 73, 104, 232));
        }
    }

    private void ClearDropFeedback()
    {
        if (_dropFeedbackCard is Border card)
        {
            card.ClearValue(Border.BorderBrushProperty);
            card.ClearValue(Border.BorderThicknessProperty);
            card.ClearValue(Border.BackgroundProperty);
        }

        if (_dropFeedbackList is ListBox list)
            list.Background = Brushes.Transparent;

        _dropFeedbackCard = null;
        _dropFeedbackList = null;
    }

    private static Brush CreateTintBrush(string colorText, double amount)
    {
        var accent = Colors.SlateBlue;
        try
        {
            if (ColorConverter.ConvertFromString(colorText) is Color parsed)
                accent = parsed;
        }
        catch (FormatException)
        {
        }

        var tint = Color.FromRgb(
            BlendWithWhite(accent.R, amount),
            BlendWithWhite(accent.G, amount),
            BlendWithWhite(accent.B, amount));
        return new SolidColorBrush(tint);
    }

    private static byte BlendWithWhite(byte channel, double amount) =>
        (byte)Math.Round(255 - (255 - channel) * amount);

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match)
                yield return match;
            foreach (var nested in FindVisualChildren<T>(child))
                yield return nested;
        }
    }

    private static T? FindVisualParent<T>(DependencyObject child) where T : DependencyObject
    {
        if (child is T match)
            return match;

        var current = child;
        while (VisualTreeHelper.GetParent(current) is DependencyObject parent)
        {
            if (parent is T parentMatch)
                return parentMatch;
            current = parent;
        }

        return null;
    }
}
