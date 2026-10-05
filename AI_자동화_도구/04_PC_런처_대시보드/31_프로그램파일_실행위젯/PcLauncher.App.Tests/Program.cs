using PcLauncher.App.Models;
using PcLauncher.App.Services;

// Run from the launcher directory with: dotnet run --project PcLauncher.App.Tests/PcLauncher.App.Tests.csproj
var cases = new (string Name, bool Expected, bool Actual)[]
{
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
