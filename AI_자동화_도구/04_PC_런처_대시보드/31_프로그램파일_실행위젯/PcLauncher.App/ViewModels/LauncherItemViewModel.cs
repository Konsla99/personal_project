using System.Windows;
using System.Windows.Media;
using PcLauncher.App.Models;
using PcLauncher.App.Services;

namespace PcLauncher.App.ViewModels;

public sealed class LauncherItemViewModel : ObservableObject
{
    private LauncherItem _model;
    private ImageSource? _icon;
    private bool _isAvailable;

    public LauncherItemViewModel(LauncherItem model)
    {
        _model = model;
        _isAvailable = IsPathAvailable(model);
    }

    public Guid Id => _model.Id;
    public Guid GroupId => _model.GroupId;
    public LauncherItemKind Kind => _model.Kind;
    public string TargetPath => _model.TargetPath;
    public string? Alias => _model.Alias;
    public int SortOrder => _model.SortOrder;
    public string DisplayName => string.IsNullOrWhiteSpace(Alias) ? GetLeafName(TargetPath) : Alias;
    public string KindLabel => Kind switch
    {
        LauncherItemKind.File => "파일",
        LauncherItemKind.Folder => "폴더",
        LauncherItemKind.Program => "프로그램",
        _ => "항목"
    };
    public Visibility LocationActionVisibility => Kind is LauncherItemKind.File or LauncherItemKind.Program
        ? Visibility.Visible
        : Visibility.Collapsed;
    public bool IsAvailable { get => _isAvailable; private set => SetProperty(ref _isAvailable, value); }
    public ImageSource? Icon { get => _icon; set => SetProperty(ref _icon, value); }

    public void Update(LauncherItem model)
    {
        _model = model;
        IsAvailable = IsPathAvailable(model);
        OnPropertyChanged(nameof(GroupId));
        OnPropertyChanged(nameof(Kind));
        OnPropertyChanged(nameof(TargetPath));
        OnPropertyChanged(nameof(Alias));
        OnPropertyChanged(nameof(SortOrder));
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(KindLabel));
        OnPropertyChanged(nameof(LocationActionVisibility));
    }

    public LauncherItem ToModel() => _model;

    private static bool IsPathAvailable(LauncherItem model) =>
        LocalPathValidator.IsAllowedLocalPath(model.TargetPath) &&
        (model.Kind == LauncherItemKind.Folder
            ? Directory.Exists(model.TargetPath)
            : File.Exists(model.TargetPath));

    private static string GetLeafName(string path)
    {
        var trimmed = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var leaf = Path.GetFileName(trimmed);
        return string.IsNullOrWhiteSpace(leaf) ? path : leaf;
    }
}
