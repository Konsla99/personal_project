using System.Windows.Media;
using PcLauncher.App.Models;
using PcLauncher.App.Services;
using PcLauncher.App.ViewModels;

// Run from the launcher directory with: dotnet run --project PcLauncher.App.Tests/PcLauncher.App.Tests.csproj
var cases = new (string Name, bool Expected, bool Actual)[]
{
    ("빈 검색어는 별칭 및 경로와 관계없이 통과한다", true,
        LauncherItemSearchFilter.Matches("", "보고서 별칭", @"C:\Work\report.pdf")),
    ("공백 검색어는 필터를 적용하지 않는다", true,
        LauncherItemSearchFilter.Matches("   ", null, @"C:\Work\report.pdf")),
    ("실제 파일 이름의 일부를 대소문자 구분 없이 찾는다", true,
        LauncherItemSearchFilter.Matches("REPORT", null, @"C:\Work\annual-report.pdf")),
    ("별칭의 일부를 대소문자 구분 없이 찾는다", true,
        LauncherItemSearchFilter.Matches("draft", "Quarterly Draft", @"C:\Work\q1.pdf")),
    ("폴더 및 상위 경로도 검색한다", true,
        LauncherItemSearchFilter.Matches("Archive", null, @"D:\Archive\2025\Notes")),
    ("별칭과 경로 모두 일치하지 않으면 제외한다", false,
        LauncherItemSearchFilter.Matches("budget", "Quarterly Draft", @"C:\Work\q1.pdf")),
    ("검색어 양끝의 공백은 무시한다", true,
        LauncherItemSearchFilter.Matches("  report  ", null, @"C:\Work\annual-report.pdf")),
    ("검색·유형·확장자 조건을 함께 만족하면 표시한다", true,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.File, ".pdf", LauncherItemKind.File,
            @"C:\Work\report.pdf", "report", null)),
    ("별칭 검색도 유형·확장자 필터와 함께 적용한다", true,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.File, ".pdf", LauncherItemKind.File,
            @"C:\Work\q1.pdf", "draft", "Quarterly Draft")),
    ("검색 조건이 맞지 않으면 유형과 확장자가 일치해도 제외한다", false,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.File, ".pdf", LauncherItemKind.File,
            @"C:\Work\report.pdf", "budget", null)),
    ("전체 유형은 폴더를 포함한다", true,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.All, "", LauncherItemKind.Folder, @"C:\Work\Notes")),
    ("폴더 필터는 폴더만 포함한다", true,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.Folder, "", LauncherItemKind.Folder, @"C:\Work\Notes")),
    ("폴더 필터는 파일을 제외한다", false,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.Folder, "", LauncherItemKind.File, @"C:\Work\report.pdf")),
    ("파일 필터는 파일을 포함한다", true,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.File, "", LauncherItemKind.File, @"C:\Work\report.pdf")),
    ("파일 필터는 프로그램으로 등록한 항목을 제외한다", false,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.File, "", LauncherItemKind.Program, @"C:\Tools\editor.exe")),
    ("실행파일 필터는 프로그램 항목을 포함한다", true,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.Program, "", LauncherItemKind.Program, @"C:\Tools\editor.exe")),
    ("실행파일 필터는 실행파일 경로라도 파일로 등록한 항목을 제외한다", false,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.Program, "", LauncherItemKind.File, @"C:\Tools\editor.exe")),
    ("유형과 확장자 필터를 함께 적용한다", true,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.File, ".pdf .md", LauncherItemKind.File, @"C:\Work\guide.md")),
    ("확장자 조건에 맞지 않으면 유형이 같아도 제외한다", false,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.File, ".pdf .md", LauncherItemKind.File, @"C:\Work\sheet.xlsx")),
    ("확장자 검색 중 폴더는 유형 필터와 무관하게 제외한다", false,
        LauncherItemFilter.Matches(LauncherItemTypeFilter.Folder, ".pdf", LauncherItemKind.Folder, @"C:\Work\report.pdf")),
    ("빈 검색어는 폴더를 포함한 모든 항목을 표시한다", true,
        LauncherExtensionFilter.Matches("", LauncherItemKind.Folder, @"C:\Work\Notes")),
    ("빈 검색어는 파일을 표시한다", true,
        LauncherExtensionFilter.Matches("", LauncherItemKind.File, @"C:\Work\report.pdf")),
    ("빈 검색어는 프로그램을 표시한다", true,
        LauncherExtensionFilter.Matches("", LauncherItemKind.Program, @"C:\Tools\editor.exe")),
    ("여러 확장자는 OR 조건으로 매칭한다", true,
        LauncherExtensionFilter.Matches(".pdf .md", LauncherItemKind.File, @"C:\Work\guide.md")),
    ("대소문자를 구분하지 않는다", true,
        LauncherExtensionFilter.Matches(".pdf .md", LauncherItemKind.File, @"C:\Work\report.PDF")),
    ("목록에 없는 확장자는 제외한다", false,
        LauncherExtensionFilter.Matches(".pdf .md", LauncherItemKind.File, @"C:\Work\sheet.xlsx")),
    ("확장자 검색 중 폴더는 제외한다", false,
        LauncherExtensionFilter.Matches(".pdf", LauncherItemKind.Folder, @"C:\Work\report.pdf")),
    ("확장자 앞의 점을 생략해도 매칭한다", true,
        LauncherExtensionFilter.Matches("pdf", LauncherItemKind.File, @"C:\Work\report.pdf"))
};

var failed = cases.Where(test => test.Expected != test.Actual).ToList();
foreach (var test in cases)
{
    Console.WriteLine($"{(test.Expected == test.Actual ? "PASS" : "FAIL")}: {test.Name}");
}

var aliasEditResult = await AliasEditRefreshesSearchAsync();
Console.WriteLine($"{(aliasEditResult ? "PASS" : "FAIL")}: 별칭 변경 및 그룹 전환 시 검색 목록을 갱신한다");

var dropTypeResult = DropPathsAreClassifiedByKind();
Console.WriteLine($"{(dropTypeResult ? "PASS" : "FAIL")}: 드롭 경로를 폴더·프로그램·파일로 분류한다");
var relativeDropPathResult = RelativeDropPathsAreRejected();
Console.WriteLine($"{(relativeDropPathResult ? "PASS" : "FAIL")}: 로컬 절대 경로가 아닌 드롭은 분류 전에 거부한다");
var stableDropGroupResult = await DroppedBatchStaysInInitialGroupAsync();
Console.WriteLine($"{(stableDropGroupResult ? "PASS" : "FAIL")}: 드롭 중 그룹을 바꿔도 전체 항목을 처음 그룹에 등록한다");
var mixedDropResult = await DroppedBatchSkipsInvalidPathAsync();
Console.WriteLine($"{(mixedDropResult ? "PASS" : "FAIL")}: 잘못된 경로가 포함된 드롭도 유효한 항목을 등록하고 결과를 알린다");
var failedDropSaveResult = await DropSaveFailureIsReportedAsync();
Console.WriteLine($"{(failedDropSaveResult ? "PASS" : "FAIL")}: 드롭 저장 실패 시 메모리 반영과 디스크 저장 상태를 구분해 알린다");
var explorerArgumentsResult = ExplorerSelectArgumentsQuoteOnlyThePath();
Console.WriteLine($"{(explorerArgumentsResult ? "PASS" : "FAIL")}: 탐색기 위치 열기 인수는 선택 경로만 따옴표로 감싼다");
var droppedLocationResult = await DroppedPathWithSpacesCanOpenLocationAsync();
Console.WriteLine($"{(droppedLocationResult ? "PASS" : "FAIL")}: 공백이 포함된 드롭 파일의 경로를 위치 열기에 전달한다");
var droppedProgramLocationResult = await DroppedProgramCanOpenItsLocationAsync();
Console.WriteLine($"{(droppedProgramLocationResult ? "PASS" : "FAIL")}: 드롭한 실행 파일도 위치 열기를 제공하고 경로를 전달한다");

return failed.Count == 0 && aliasEditResult && dropTypeResult && relativeDropPathResult && stableDropGroupResult && mixedDropResult && failedDropSaveResult && explorerArgumentsResult && droppedLocationResult && droppedProgramLocationResult ? 0 : 1;

static bool ExplorerSelectArgumentsQuoteOnlyThePath()
{
    const string targetPath = @"C:\Users\Tester\Documents\Work Files\run-test.bat";
    var startInfo = WindowsShellService.CreateExplorerStartInfo(targetPath);
    return startInfo.FileName == "explorer.exe"
        && startInfo.UseShellExecute
        && startInfo.Arguments == $"/select,\"{targetPath}\"";
}

static async Task<bool> DroppedPathWithSpacesCanOpenLocationAsync()
{
    var testDirectory = Path.Combine(Path.GetTempPath(), $"PcLauncher.Drop Location Tests.{Guid.NewGuid():N}");
    Directory.CreateDirectory(testDirectory);

    try
    {
        var targetPath = Path.Combine(testDirectory, "run test.bat");
        await File.WriteAllTextAsync(targetPath, "@echo off");

        var shell = new TestWindowsShellService();
        var viewModel = new MainViewModel(
            new CatalogStore(Path.Combine(testDirectory, "catalog.json")),
            shell);
        await viewModel.InitializeAsync();
        await viewModel.AddDroppedItemsAsync([targetPath]);
        var item = viewModel.Items.Single();
        viewModel.ShowItemLocation(item);

        return string.Equals(item.TargetPath, targetPath, StringComparison.OrdinalIgnoreCase)
            && string.Equals(shell.LastShownPath, targetPath, StringComparison.OrdinalIgnoreCase);
    }
    finally
    {
        Directory.Delete(testDirectory, recursive: true);
    }
}

static async Task<bool> DroppedProgramCanOpenItsLocationAsync()
{
    var testDirectory = Path.Combine(Path.GetTempPath(), $"PcLauncher.Drop Program Location Tests.{Guid.NewGuid():N}");
    Directory.CreateDirectory(testDirectory);

    try
    {
        var targetPath = Path.Combine(testDirectory, "my tool.exe");
        await File.WriteAllTextAsync(targetPath, "test executable placeholder");

        var shell = new TestWindowsShellService();
        var viewModel = new MainViewModel(
            new CatalogStore(Path.Combine(testDirectory, "catalog.json")),
            shell);
        await viewModel.InitializeAsync();
        await viewModel.AddDroppedItemsAsync([targetPath]);
        var item = viewModel.Items.Single();
        viewModel.ShowItemLocation(item);

        return item.Kind == LauncherItemKind.Program
            && item.LocationActionVisibility == System.Windows.Visibility.Visible
            && string.Equals(shell.LastShownPath, targetPath, StringComparison.OrdinalIgnoreCase);
    }
    finally
    {
        Directory.Delete(testDirectory, recursive: true);
    }
}

static async Task<bool> AliasEditRefreshesSearchAsync()
{
    var testDirectory = Path.Combine(Path.GetTempPath(), $"PcLauncher.Tests.{Guid.NewGuid():N}");
    Directory.CreateDirectory(testDirectory);

    try
    {
        var targetPath = Path.Combine(testDirectory, "quarterly-report.pdf");
        await File.WriteAllTextAsync(targetPath, string.Empty);

        var viewModel = new MainViewModel(
            new CatalogStore(Path.Combine(testDirectory, "catalog.json")),
            new TestWindowsShellService());
        await viewModel.InitializeAsync();
        await viewModel.AddItemAsync(LauncherItemKind.File, targetPath);

        var item = viewModel.Items.Single();
        await viewModel.EditAliasAsync(item, "Quarterly Draft");
        viewModel.SearchQuery = "draft";
        var itemInitiallyMatches = viewModel.Items.Contains(item);

        await viewModel.EditAliasAsync(item, "Final");
        var aliasEditHidesItem = viewModel.Items.Count == 0;

        viewModel.SearchQuery = "report";
        var targetPathMatches = viewModel.Items.Contains(item);
        await viewModel.AddGroupAsync("두 번째 그룹");
        var groupSwitchResetsSearch = string.IsNullOrEmpty(viewModel.SearchQuery) && viewModel.Items.Count == 0;

        return itemInitiallyMatches && aliasEditHidesItem && targetPathMatches && groupSwitchResetsSearch;
    }
    finally
    {
        Directory.Delete(testDirectory, recursive: true);
    }
}

static bool DropPathsAreClassifiedByKind()
{
    var testDirectory = Path.Combine(Path.GetTempPath(), $"PcLauncher.DropTests.{Guid.NewGuid():N}");
    var executableNamedFolder = Path.Combine(testDirectory, "folder.exe");
    Directory.CreateDirectory(executableNamedFolder);

    try
    {
        var cases = new (string Name, LauncherItemKind Expected, LauncherItemKind Actual)[]
        {
            ("디렉터리 이름이 exe로 끝나도 폴더로 분류한다", LauncherItemKind.Folder,
                LauncherItemDropClassifier.Resolve(executableNamedFolder)),
            ("exe 파일은 프로그램으로 분류한다", LauncherItemKind.Program,
                LauncherItemDropClassifier.Resolve(Path.Combine(testDirectory, "editor.EXE"))),
            ("lnk 파일은 프로그램으로 분류한다", LauncherItemKind.Program,
                LauncherItemDropClassifier.Resolve(Path.Combine(testDirectory, "editor.LNK"))),
            ("일반 문서는 파일로 분류한다", LauncherItemKind.File,
                LauncherItemDropClassifier.Resolve(Path.Combine(testDirectory, "notes.pdf")))
        };

        foreach (var test in cases)
        {
            Console.WriteLine($"{(test.Expected == test.Actual ? "PASS" : "FAIL")}: {test.Name}");
        }

        return cases.All(test => test.Expected == test.Actual);
    }
    finally
    {
        Directory.Delete(testDirectory, recursive: true);
    }
}

static bool RelativeDropPathsAreRejected()
{
    try
    {
        _ = LauncherItemDropClassifier.Resolve("relative.exe");
        return false;
    }
    catch (ArgumentException)
    {
        return true;
    }
}

static async Task<bool> DroppedBatchStaysInInitialGroupAsync()
{
    var testDirectory = Path.Combine(Path.GetTempPath(), $"PcLauncher.DropBatchTests.{Guid.NewGuid():N}");
    Directory.CreateDirectory(testDirectory);

    var shell = new BlockingWindowsShellService();
    Task? dropTask = null;
    try
    {
        var firstPath = Path.Combine(testDirectory, "first.pdf");
        var secondPath = Path.Combine(testDirectory, "second.md");
        await File.WriteAllTextAsync(firstPath, string.Empty);
        await File.WriteAllTextAsync(secondPath, string.Empty);

        var store = new CatalogStore(Path.Combine(testDirectory, "catalog.json"));
        var viewModel = new MainViewModel(store, shell);
        await viewModel.InitializeAsync();
        var initialGroup = viewModel.Groups[0];

        await viewModel.AddGroupAsync("두 번째 그룹");
        var secondGroup = viewModel.Groups.Single(group => group.Name == "두 번째 그룹");
        viewModel.SelectedGroup = initialGroup;

        dropTask = viewModel.AddDroppedItemsAsync([firstPath, secondPath]);
        await shell.FirstIconRequested.WaitAsync(TimeSpan.FromSeconds(10));
        viewModel.SelectedGroup = secondGroup;
        shell.ReleaseFirstIconLoad();
        await dropTask;

        var catalog = await store.LoadAsync();
        return catalog.Items.Count == 2
            && catalog.Items.All(item => item.GroupId == initialGroup.Id)
            && viewModel.Items.Count == 0;
    }
    finally
    {
        shell.ReleaseFirstIconLoad();
        try
        {
            if (dropTask is not null)
            {
                await dropTask;
            }
        }
        finally
        {
            Directory.Delete(testDirectory, recursive: true);
        }
    }
}

static async Task<bool> DroppedBatchSkipsInvalidPathAsync()
{
    var testDirectory = Path.Combine(Path.GetTempPath(), $"PcLauncher.DropInvalidTests.{Guid.NewGuid():N}");
    Directory.CreateDirectory(testDirectory);

    try
    {
        var validPath = Path.Combine(testDirectory, "valid.pdf");
        await File.WriteAllTextAsync(validPath, string.Empty);

        var store = new CatalogStore(Path.Combine(testDirectory, "catalog.json"));
        var viewModel = new MainViewModel(store, new TestWindowsShellService());
        await viewModel.InitializeAsync();
        await viewModel.AddDroppedItemsAsync([validPath, "relative.exe"]);

        var catalog = await store.LoadAsync();
        return catalog.Items.Count == 1
            && string.Equals(catalog.Items[0].TargetPath, validPath, StringComparison.OrdinalIgnoreCase)
            && viewModel.StatusMessage.Contains("1개를 추가하고 1개를 건너뛰었습니다", StringComparison.Ordinal);
    }
    finally
    {
        Directory.Delete(testDirectory, recursive: true);
    }
}

static async Task<bool> DropSaveFailureIsReportedAsync()
{
    var testDirectory = Path.Combine(Path.GetTempPath(), $"PcLauncher.DropSaveTests.{Guid.NewGuid():N}");
    Directory.CreateDirectory(testDirectory);

    try
    {
        var validPath = Path.Combine(testDirectory, "valid.pdf");
        await File.WriteAllTextAsync(validPath, string.Empty);

        var catalogParentFile = Path.Combine(testDirectory, "catalog-parent");
        await File.WriteAllTextAsync(catalogParentFile, "blocks directory creation");
        var store = new CatalogStore(Path.Combine(catalogParentFile, "catalog.json"));
        var viewModel = new MainViewModel(store, new TestWindowsShellService());
        await viewModel.InitializeAsync();
        await viewModel.AddDroppedItemsAsync([validPath]);

        return viewModel.Items.Count == 1
            && viewModel.StatusMessage.Contains("앱 목록에 반영했지만 저장하지 못했습니다", StringComparison.Ordinal);
    }
    finally
    {
        Directory.Delete(testDirectory, recursive: true);
    }
}

sealed class TestWindowsShellService : IWindowsShellService
{
    public string? LastShownPath { get; private set; }

    public Task<ImageSource?> GetIconAsync(
        string targetPath,
        bool isFolder,
        CancellationToken cancellationToken = default) => Task.FromResult<ImageSource?>(null);

    public void Open(string targetPath) { }

    public void ShowInExplorer(string targetPath) => LastShownPath = targetPath;
}

sealed class BlockingWindowsShellService : IWindowsShellService
{
    private readonly TaskCompletionSource<bool> _firstIconRequested =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<bool> _iconLoadReleased =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _iconRequestCount;

    public Task FirstIconRequested => _firstIconRequested.Task;

    public async Task<ImageSource?> GetIconAsync(
        string targetPath,
        bool isFolder,
        CancellationToken cancellationToken = default)
    {
        if (Interlocked.Increment(ref _iconRequestCount) == 1)
        {
            _firstIconRequested.TrySetResult(true);
            await _iconLoadReleased.Task.WaitAsync(cancellationToken);
        }

        return null;
    }

    public void ReleaseFirstIconLoad() => _iconLoadReleased.TrySetResult(true);

    public void Open(string targetPath) { }

    public void ShowInExplorer(string targetPath) { }
}
