using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.Json;
using PcLauncher.App.Models;
using PcLauncher.App.Services;

namespace PcLauncher.App.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly CatalogStore _store;
    private readonly IWindowsShellService _shell;
    private readonly List<LauncherItemViewModel> _groupItems = [];
    private LauncherCatalog _catalog = LauncherCatalog.CreateDefault();
    private LauncherGroupViewModel? _selectedGroup;
    private string _statusMessage = "이 앱은 로컬 항목만 사용합니다.";
    private string _extensionQuery = string.Empty;
    private string _searchQuery = string.Empty;
    private LauncherItemTypeFilter _itemTypeFilter = LauncherItemTypeFilter.All;
    private bool _isAlwaysOnTop;
    private bool _isInitialized;

    public MainViewModel(CatalogStore store, IWindowsShellService shell)
    {
        _store = store;
        _shell = shell;
    }

    public ObservableCollection<LauncherGroupViewModel> Groups { get; } = [];
    public ObservableCollection<LauncherItemViewModel> Items { get; } = [];

    public string ExtensionQuery
    {
        get => _extensionQuery;
        set
        {
            if (SetProperty(ref _extensionQuery, value))
            {
                ApplyItemFilters();
            }
        }
    }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (SetProperty(ref _searchQuery, value))
            {
                ApplyItemFilters();
            }
        }
    }

    public LauncherItemTypeFilter ItemTypeFilter
    {
        get => _itemTypeFilter;
        set
        {
            if (SetProperty(ref _itemTypeFilter, value))
            {
                ApplyItemFilters();
            }
        }
    }

    public LauncherGroupViewModel? SelectedGroup
    {
        get => _selectedGroup;
        set
        {
            if (SetProperty(ref _selectedGroup, value) && _isInitialized)
            {
                ExtensionQuery = string.Empty;
                SearchQuery = string.Empty;
                ItemTypeFilter = LauncherItemTypeFilter.All;
                _ = RefreshItemsAsync();
            }
        }
    }

    public string SelectedGroupName => SelectedGroup?.Name ?? "그룹을 선택해 주세요";
    public string EmptyStateMessage => _groupItems.Count == 0
        ? "이 그룹에 아직 항목이 없습니다. 위의 파일·폴더·프로그램 버튼으로 추가해 보세요."
        : "현재 필터와 일치하는 항목이 없습니다.";
    public string StatusMessage { get => _statusMessage; private set => SetProperty(ref _statusMessage, value); }

    public bool IsAlwaysOnTop
    {
        get => _isAlwaysOnTop;
        set
        {
            if (SetProperty(ref _isAlwaysOnTop, value) && _isInitialized)
            {
                _ = SaveCatalogAsync("항상 위 설정을 저장했습니다.");
            }
        }
    }

    public async Task InitializeAsync()
    {
        try
        {
            _catalog = await _store.LoadAsync();
            if (!string.IsNullOrWhiteSpace(_store.RecoveryNotice))
            {
                StatusMessage = _store.RecoveryNotice;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _catalog = LauncherCatalog.CreateDefault();
            StatusMessage = $"로컬 목록을 읽지 못했습니다. 원본 파일은 유지했습니다. {ex.Message}";
        }

        if (_catalog.Groups.Count == 0)
        {
            _catalog = _catalog with { Groups = LauncherCatalog.CreateDefault().Groups };
        }

        _isAlwaysOnTop = _catalog.AlwaysOnTop;
        OnPropertyChanged(nameof(IsAlwaysOnTop));

        Groups.Clear();
        foreach (var group in _catalog.Groups.OrderBy(group => group.SortOrder))
        {
            Groups.Add(new LauncherGroupViewModel(group));
        }

        _isInitialized = true;
        SelectedGroup = Groups.FirstOrDefault();
        if (SelectedGroup is null)
        {
            await RefreshItemsAsync();
        }

        OnPropertyChanged(nameof(SelectedGroupName));
    }

    public async Task AddGroupAsync(string name)
    {
        var normalizedName = NormalizeGroupName(name);
        if (_catalog.Groups.Any(group => string.Equals(group.Name, normalizedName, StringComparison.CurrentCultureIgnoreCase)))
        {
            StatusMessage = "같은 이름의 그룹이 이미 있습니다.";
            return;
        }

        var group = new LauncherGroup(Guid.NewGuid(), normalizedName, Groups.Count);
        _catalog = _catalog with { Groups = [.. _catalog.Groups, group] };
        Groups.Add(new LauncherGroupViewModel(group));
        SelectedGroup = Groups[^1];
        OnPropertyChanged(nameof(SelectedGroupName));
        await SaveCatalogAsync("그룹을 추가했습니다.");
    }

    public async Task RenameSelectedGroupAsync(string name)
    {
        if (SelectedGroup is null)
        {
            return;
        }

        var normalizedName = NormalizeGroupName(name);
        if (_catalog.Groups.Any(group => group.Id != SelectedGroup.Id &&
            string.Equals(group.Name, normalizedName, StringComparison.CurrentCultureIgnoreCase)))
        {
            StatusMessage = "같은 이름의 그룹이 이미 있습니다.";
            return;
        }

        ReplaceGroup(SelectedGroup.Id, group => group with { Name = normalizedName });
        SelectedGroup.Update(_catalog.Groups.Single(group => group.Id == SelectedGroup.Id));
        OnPropertyChanged(nameof(SelectedGroupName));
        await SaveCatalogAsync("그룹 이름을 변경했습니다.");
    }

    public async Task MoveSelectedGroupAsync(int offset)
    {
        if (SelectedGroup is null)
        {
            return;
        }

        var ordered = _catalog.Groups.OrderBy(group => group.SortOrder).ToList();
        var currentIndex = ordered.FindIndex(group => group.Id == SelectedGroup.Id);
        var nextIndex = currentIndex + offset;
        if (currentIndex < 0 || nextIndex < 0 || nextIndex >= ordered.Count)
        {
            return;
        }

        (ordered[currentIndex], ordered[nextIndex]) = (ordered[nextIndex], ordered[currentIndex]);
        _catalog = _catalog with
        {
            Groups = ordered.Select((group, index) => group with { SortOrder = index }).ToList()
        };

        var selectedId = SelectedGroup.Id;
        Groups.Clear();
        foreach (var group in _catalog.Groups.OrderBy(group => group.SortOrder))
        {
            Groups.Add(new LauncherGroupViewModel(group));
        }

        SelectedGroup = Groups.First(group => group.Id == selectedId);
        OnPropertyChanged(nameof(SelectedGroupName));
        await SaveCatalogAsync("그룹 순서를 변경했습니다.");
    }

    public async Task AddItemAsync(LauncherItemKind kind, string path)
    {
        var groupId = SelectedGroup?.Id;
        if (await AddItemToGroupAsync(kind, path, groupId))
        {
            await SaveCatalogAsync("즐겨찾기에 추가했습니다.");
        }
    }

    public async Task AddDroppedItemsAsync(IEnumerable<string> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        var groupId = SelectedGroup?.Id;
        if (groupId is null)
        {
            StatusMessage = "먼저 그룹을 선택해 주세요.";
            return;
        }

        var distinctPaths = paths
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (distinctPaths.Count == 0)
        {
            return;
        }

        var addedCount = 0;
        var skippedCount = 0;
        var lastFailureMessage = string.Empty;
        foreach (var path in distinctPaths)
        {
            try
            {
                var kind = LauncherItemDropClassifier.Resolve(path);
                if (await AddItemToGroupAsync(kind, path, groupId))
                {
                    addedCount++;
                }
                else
                {
                    skippedCount++;
                    lastFailureMessage = StatusMessage;
                }
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
            {
                skippedCount++;
                lastFailureMessage = $"항목을 등록하지 못했습니다. {ex.Message}";
                StatusMessage = lastFailureMessage;
            }
        }

        if (addedCount > 0)
        {
            if (!await SaveCatalogAsync("즐겨찾기에 추가했습니다."))
            {
                var saveFailureMessage = StatusMessage;
                var skippedSummary = skippedCount > 0 ? $" {skippedCount}개를 건너뛰었습니다." : string.Empty;
                StatusMessage = $"드롭한 항목 {addedCount}개를 앱 목록에 반영했지만 저장하지 못했습니다.{skippedSummary} {saveFailureMessage}";
                return;
            }

            StatusMessage = skippedCount == 0
                ? $"드롭한 항목 {addedCount}개를 즐겨찾기에 추가했습니다."
                : $"드롭한 항목 {addedCount}개를 추가하고 {skippedCount}개를 건너뛰었습니다. {lastFailureMessage}";
        }
        else if (skippedCount > 1)
        {
            StatusMessage = $"드롭한 항목 {skippedCount}개를 등록하지 못했습니다. {lastFailureMessage}";
        }
    }

    private async Task<bool> AddItemToGroupAsync(LauncherItemKind kind, string path, Guid? groupId)
    {
        if (groupId is null)
        {
            StatusMessage = "먼저 그룹을 선택해 주세요.";
            return false;
        }

        try
        {
            var normalizedPath = LocalPathValidator.NormalizeAndValidate(kind, path);
            if (kind == LauncherItemKind.Program &&
                !string.Equals(Path.GetExtension(normalizedPath), ".exe", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(Path.GetExtension(normalizedPath), ".lnk", StringComparison.OrdinalIgnoreCase))
            {
                StatusMessage = "프로그램은 .exe 또는 .lnk 파일만 등록할 수 있습니다.";
                return false;
            }

            if (_catalog.Items.Any(item => item.GroupId == groupId.Value &&
                string.Equals(item.TargetPath, normalizedPath, StringComparison.OrdinalIgnoreCase)))
            {
                StatusMessage = "이 항목은 현재 그룹에 이미 등록되어 있습니다.";
                return false;
            }

            var item = new LauncherItem(
                Guid.NewGuid(),
                groupId.Value,
                kind,
                normalizedPath,
                null,
                _catalog.Items.Where(existing => existing.GroupId == groupId.Value)
                    .Select(existing => existing.SortOrder)
                    .DefaultIfEmpty(-1)
                    .Max() + 1);

            _catalog = _catalog with { Items = [.. _catalog.Items, item] };
            if (SelectedGroup?.Id == groupId.Value)
            {
                var viewModel = new LauncherItemViewModel(item);
                _groupItems.Add(viewModel);
                ApplyItemFilters();
                await LoadIconAsync(viewModel);
            }

            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            StatusMessage = $"항목을 등록하지 못했습니다. {ex.Message}";
            return false;
        }
    }

    public async Task EditAliasAsync(LauncherItemViewModel? itemViewModel, string alias)
    {
        if (itemViewModel is null)
        {
            return;
        }

        var normalizedAlias = string.IsNullOrWhiteSpace(alias) ? null : alias.Trim();
        if (normalizedAlias?.Length > 80)
        {
            StatusMessage = "별칭은 80자 이내로 입력해 주세요.";
            return;
        }

        UpdateItem(itemViewModel.Id, item => item with { Alias = normalizedAlias });
        itemViewModel.Update(_catalog.Items.Single(item => item.Id == itemViewModel.Id));
        ApplyItemFilters();
        await SaveCatalogAsync("별칭을 저장했습니다. 실제 파일명과 경로는 바뀌지 않았습니다.");
    }

    public async Task RemoveItemAsync(LauncherItemViewModel? itemViewModel)
    {
        if (itemViewModel is null)
        {
            return;
        }

        _catalog = _catalog with { Items = _catalog.Items.Where(item => item.Id != itemViewModel.Id).ToList() };
        _groupItems.Remove(itemViewModel);
        ApplyItemFilters();
        await SaveCatalogAsync("즐겨찾기에서 제거했습니다. 실제 파일은 변경하지 않았습니다.");
    }

    public void OpenItem(LauncherItemViewModel? itemViewModel)
    {
        if (itemViewModel is null)
        {
            return;
        }

        try
        {
            _shell.Open(itemViewModel.TargetPath);
            StatusMessage = $"'{itemViewModel.DisplayName}'을(를) 열었습니다.";
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            StatusMessage = $"항목을 열지 못했습니다. {ex.Message}";
        }
    }

    public void ShowItemLocation(LauncherItemViewModel? itemViewModel)
    {
        if (itemViewModel is null || itemViewModel.Kind is not (LauncherItemKind.File or LauncherItemKind.Program))
        {
            return;
        }

        try
        {
            _shell.ShowInExplorer(itemViewModel.TargetPath);
            StatusMessage = "위치를 탐색기에서 열었습니다.";
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            StatusMessage = $"위치를 열지 못했습니다. {ex.Message}";
        }
    }

    private async Task RefreshItemsAsync()
    {
        _groupItems.Clear();
        if (SelectedGroup is null)
        {
            ApplyItemFilters();
            return;
        }

        var groupItems = _catalog.Items
            .Where(item => item.GroupId == SelectedGroup.Id)
            .OrderBy(item => item.SortOrder)
            .Select(item => new LauncherItemViewModel(item))
            .ToList();

        _groupItems.AddRange(groupItems);
        ApplyItemFilters();

        await Task.WhenAll(groupItems.Select(LoadIconAsync));
        OnPropertyChanged(nameof(SelectedGroupName));
    }

    private void ApplyItemFilters()
    {
        Items.Clear();
        foreach (var item in _groupItems.Where(item =>
            LauncherItemFilter.Matches(
                ItemTypeFilter,
                ExtensionQuery,
                item.Kind,
                item.TargetPath,
                SearchQuery,
                item.Alias)))
        {
            Items.Add(item);
        }

        OnPropertyChanged(nameof(EmptyStateMessage));
    }

    private async Task LoadIconAsync(LauncherItemViewModel item)
    {
        if (!LocalPathValidator.IsAllowedLocalPath(item.TargetPath))
        {
            return;
        }

        try
        {
            item.Icon = await _shell.GetIconAsync(item.TargetPath, item.Kind == LauncherItemKind.Folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception or ArgumentException)
        {
            item.Icon = null;
        }
    }

    private async Task<bool> SaveCatalogAsync(string successMessage)
    {
        try
        {
            _catalog = _catalog with { AlwaysOnTop = IsAlwaysOnTop };
            await _store.SaveAsync(_catalog);
            StatusMessage = successMessage;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            StatusMessage = $"목록을 저장하지 못했습니다. 기존 저장 파일은 유지됩니다. {ex.Message}";
            return false;
        }
    }

    private void ReplaceGroup(Guid id, Func<LauncherGroup, LauncherGroup> update)
    {
        _catalog = _catalog with
        {
            Groups = _catalog.Groups.Select(group => group.Id == id ? update(group) : group).ToList()
        };
    }

    private void UpdateItem(Guid id, Func<LauncherItem, LauncherItem> update)
    {
        _catalog = _catalog with
        {
            Items = _catalog.Items.Select(item => item.Id == id ? update(item) : item).ToList()
        };
    }

    private static string NormalizeGroupName(string name)
    {
        var normalized = name.Trim();
        if (normalized.Length == 0 || normalized.Length > 40)
        {
            throw new ArgumentException("그룹 이름은 1자 이상 40자 이내로 입력해 주세요.");
        }

        return normalized;
    }
}
