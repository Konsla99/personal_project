using PcLauncher.App.Models;

namespace PcLauncher.App.ViewModels;

public sealed class LauncherGroupViewModel : ObservableObject
{
    private string _name;
    private int _sortOrder;

    public LauncherGroupViewModel(LauncherGroup group)
    {
        Id = group.Id;
        _name = group.Name;
        _sortOrder = group.SortOrder;
    }

    public Guid Id { get; }
    public string Name { get => _name; private set => SetProperty(ref _name, value); }
    public int SortOrder { get => _sortOrder; private set => SetProperty(ref _sortOrder, value); }

    public void Update(LauncherGroup group)
    {
        Name = group.Name;
        SortOrder = group.SortOrder;
    }

    public LauncherGroup ToModel() => new(Id, Name, SortOrder);
}
