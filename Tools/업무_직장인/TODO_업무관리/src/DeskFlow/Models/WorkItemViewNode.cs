using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DeskFlow.Models;

public sealed class WorkItemViewNode : INotifyPropertyChanged
{
    private bool _isExpanded;
    private bool _isSelected;

    public WorkItem Item { get; }
    public int Depth { get; }
    public IReadOnlyList<WorkItemViewNode> Children { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
                return;

            _isSelected = value;
            OnPropertyChanged();
        }
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set
        {
            if (_isExpanded == value)
                return;

            _isExpanded = value;
            OnPropertyChanged();
        }
    }

    public WorkItemViewNode(WorkItem item, int depth, IReadOnlyList<WorkItemViewNode> children, bool isExpanded)
    {
        Item = item;
        Depth = depth;
        Children = children;
        _isExpanded = isExpanded;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
