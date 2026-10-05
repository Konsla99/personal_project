using PcLauncher.App.Models;
using PcLauncher.App.Services;

// Run from the launcher directory with: dotnet run --project PcLauncher.App.Tests/PcLauncher.App.Tests.csproj
var cases = new (string Name, bool Expected, bool Actual)[]
{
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

return failed.Count == 0 ? 0 : 1;
