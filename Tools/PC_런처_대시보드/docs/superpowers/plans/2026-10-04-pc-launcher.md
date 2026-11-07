# PC 런처 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:executing-plans` to implement this plan task by task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Windows에서 로컬 파일·폴더·프로그램을 그룹별로 관리하고 실행하는 오프라인 PC 런처 MVP를 만든다.

**Architecture:** WPF 앱과 Windows SDK MakePri/MakeAppx 로컬 패키징 스크립트를 사용한다. MVVM 화면은 `%LOCALAPPDATA%\PcLauncher\catalog.json` 로컬 저장소와 Windows Shell 서비스를 호출하고, 파일 아이콘·실행·탐색기 위치 열기는 Shell 경계 안에 둔다.

**Tech Stack:** C# / .NET 10 LTS / WPF / XAML / `System.Text.Json` / Windows Shell P/Invoke / Store용 MSIX, self-contained x64.

**Spec:** `docs/superpowers/specs/2026-10-04-pc-launcher-design.md`

## Global Constraints

- 앱은 Windows 전용 C# WPF 앱이다.
- 런타임 데이터는 로컬 카탈로그에만 저장하며 네트워크 요청, 계정, 분석, 클라우드 동기화를 추가하지 않는다.
- URL, UNC 경로, `DriveType.Network` 경로는 즐겨찾기에 등록하지 않는다.
- 별칭은 앱 표시 이름만 바꾸며 등록 대상 경로나 실제 파일명을 변경하지 않는다.
- MVP는 Microsoft Store용 MSIX로 패키징하고, Store 제출이나 게시를 하지 않는다.
- .NET 10 런타임은 self-contained 패키지에 포함한다.
- Windows Shell 아이콘 핸들은 해제하고 Shell 아이콘 조회로 UI 스레드를 막지 않는다.
- 자동 시작, 전역 단축키, 파일 관리, 클라우드 기능은 구현하지 않는다.

## Review Focus

- 등록 대상이 이동·삭제되었을 때 카탈로그를 지우지 않고 사용할 수 없는 상태로 표시한다.
- 별칭 편집은 표시 문자열만 바꾸고 `TargetPath`를 보존한다.
- URL, UNC, 네트워크 드라이브를 거부하고 공백·한글 경로는 기본 앱 및 Explorer에 온전히 전달한다.
- Shell 아이콘 조회는 UI 응답을 막지 않고 아이콘 핸들을 누수하지 않는다.
- JSON 읽기·쓰기 실패 시 기존 카탈로그를 보존하고 오류를 사용자에게 알린다.

---

### Task 1: 개발 환경과 WPF/MSIX 뼈대

**Files:**
- Create: `프로그램파일_실행위젯/PcLauncher.sln`
- Create: `프로그램파일_실행위젯/PcLauncher.App/PcLauncher.App.csproj`
- Create: `프로그램파일_실행위젯/PcLauncher.App/App.xaml`
- Create: `프로그램파일_실행위젯/PcLauncher.App/App.xaml.cs`
- Create: `프로그램파일_실행위젯/PcLauncher.Package/Build-Msix.ps1`
- Create: `프로그램파일_실행위젯/PcLauncher.Package/Package.appxmanifest`

**Interfaces:**
- Produces: WPF application entry point `PcLauncher.App.App`; `Build-Msix.ps1` publishes the WPF app and packages it as an unsigned local x64 MSIX.

- [x] Install/enable .NET 10 SDK and verify Windows SDK MakePri/MakeAppx tools; create the WPF project targeting `net10.0-windows`.
- [x] Create the solution and MSIX manifest/assets; set package architecture to x64 without a network capability.
- [x] Configure self-contained Release publishing and a local package identity placeholder.
- [x] Build the WPF solution in Debug and resolve compiler errors.
- [x] Create an MSIX from a Release self-contained publish and confirm package manifest validation succeeds.
- [ ] Launch the app once and visually confirm the main window.

### Task 2: Catalog models and resilient local storage

**Files:**
- Create: `프로그램파일_실행위젯/PcLauncher.App/Models/LauncherGroup.cs`
- Create: `프로그램파일_실행위젯/PcLauncher.App/Models/LauncherItem.cs`
- Create: `프로그램파일_실행위젯/PcLauncher.App/Models/LauncherCatalog.cs`
- Create: `프로그램파일_실행위젯/PcLauncher.App/Services/CatalogStore.cs`

**Interfaces:**
- `LauncherGroup(Guid Id, string Name, int SortOrder)`.
- `LauncherItem(Guid Id, Guid GroupId, LauncherItemKind Kind, string TargetPath, string? Alias, int SortOrder)`.
- `LauncherCatalog(List<LauncherGroup> Groups, List<LauncherItem> Items)`.
- `Task<LauncherCatalog> CatalogStore.LoadAsync(CancellationToken cancellationToken = default)`.
- `Task CatalogStore.SaveAsync(LauncherCatalog catalog, CancellationToken cancellationToken = default)`.

- [x] Define the group, item-kind, item, and catalog records; normalize and validate paths when registering favorites.
- [x] Implement JSON loading from local application data; create one default group when no catalog exists and back up malformed JSON.
- [x] Implement save through a same-directory temporary file and replace/move so an interrupted save does not truncate the previous catalog.
- [ ] Build the solution and confirm the app still launches with an empty catalog.

### Task 3: Main window, group navigation, and always-on-top

**Files:**
- Create: `프로그램파일_실행위젯/PcLauncher.App/ViewModels/ObservableObject.cs`
- Create: `프로그램파일_실행위젯/PcLauncher.App/ViewModels/MainViewModel.cs`
- Create: `프로그램파일_실행위젯/PcLauncher.App/ViewModels/LauncherGroupViewModel.cs`
- Create: `프로그램파일_실행위젯/PcLauncher.App/ViewModels/LauncherItemViewModel.cs`
- Create: `프로그램파일_실행위젯/PcLauncher.App/MainWindow.xaml`
- Create: `프로그램파일_실행위젯/PcLauncher.App/MainWindow.xaml.cs`

**Interfaces:**
- `MainViewModel.Groups : ObservableCollection<LauncherGroupViewModel>`.
- `MainViewModel.Items : ObservableCollection<LauncherItemViewModel>` for the selected group.
- Group actions are wired from the WPF view to async view-model methods.
- `LauncherItemViewModel` exposes display name, path, kind, and availability.

- [x] Add a compact resizable dashboard with group navigation, item area, and add/edit controls.
- [x] Bind group create, rename, selection, and up/down ordering actions to the catalog.
- [x] Add a topmost toggle backed by WPF `Window.Topmost` and persist its setting locally.
- [ ] Build and launch; confirm the default group appears and group changes persist after restart.

### Task 4: Favorite registration, aliases, and removal

**Files:**
- Modify: `프로그램파일_실행위젯/PcLauncher.App/ViewModels/MainViewModel.cs`
- Modify: `프로그램파일_실행위젯/PcLauncher.App/MainWindow.xaml`
- Modify: `프로그램파일_실행위젯/PcLauncher.App/MainWindow.xaml.cs`
- Create: `프로그램파일_실행위젯/PcLauncher.App/Views/TextPromptWindow.xaml`
- Create: `프로그램파일_실행위젯/PcLauncher.App/Views/TextPromptWindow.xaml.cs`

**Interfaces:**
- Commands: `AddFileCommand`, `AddFolderCommand`, `AddProgramCommand`, `EditAliasCommand`, `RemoveItemCommand`.
- `MainViewModel.AddItemAsync(LauncherItemKind kind, string path)` uses the selected group.
- `LauncherItemViewModel.DisplayName` returns non-blank alias or the path's current leaf name.

- [x] Add file, folder, and program selection using standard Windows file/folder dialogs; reject URL, UNC, and network-drive targets.
- [x] Prevent duplicate registration of the same normalized path within a group.
- [x] Add alias editing and item removal; ensure only `Alias` changes when an alias is saved.
- [ ] Build and launch; register a file with spaces and Korean characters in its path, set an alias, restart, and confirm the original path remains intact.

### Task 5: Explorer icons and Shell actions

**Files:**
- Create: `프로그램파일_실행위젯/PcLauncher.App/Services/IWindowsShellService.cs`
- Create: `프로그램파일_실행위젯/PcLauncher.App/Services/WindowsShellService.cs`
- Modify: `프로그램파일_실행위젯/PcLauncher.App/ViewModels/MainViewModel.cs`
- Modify: `프로그램파일_실행위젯/PcLauncher.App/ViewModels/LauncherItemViewModel.cs`
- Modify: `프로그램파일_실행위젯/PcLauncher.App/MainWindow.xaml`

**Interfaces:**
- `Task<ImageSource?> IWindowsShellService.GetIconAsync(string targetPath, CancellationToken cancellationToken = default)`.
- `void IWindowsShellService.Open(string targetPath)`.
- `void IWindowsShellService.ShowInExplorer(string targetPath)`.

- [x] Retrieve each path's icon with `SHGetFileInfo` on a worker thread and convert its `HICON` to a frozen WPF `ImageSource`.
- [x] Release every returned icon handle with `DestroyIcon`, including error and cancellation paths.
- [x] Open files, folders, and programs with shell execution; provide `열기` and separate `위치 열기` actions for files.
- [x] Launch Explorer with an argument-safe `/select,` argument for file targets; report missing paths without deleting catalog entries.
- [ ] Build and launch; confirm distinct file-open and location-open actions and correct icons for a document, folder, and program.

### Task 6: MSIX package, offline review, and release notes

**Files:**
- Modify: `프로그램파일_실행위젯/PcLauncher.Package/Package.appxmanifest`
- Modify: `프로그램파일_실행위젯/PcLauncher.Package/Build-Msix.ps1`
- Modify: `README.md`
- Create: `프로그램파일_실행위젯/PcLauncher.Package/README.md`

**Interfaces:**
- Produces: Release x64 local MSIX package artifact; Partner Center identity and Store upload package remain future work.

- [x] Confirm the manifest requests only capabilities required for a local desktop launcher and contains no network capability.
- [x] Publish the WPF app self-contained and package the output with MakePri/MakeAppx.
- [x] Inspect the generated package identity, architecture, runtime inclusion, and manifest capabilities.
- [x] Search app source and dependencies for networking, telemetry, analytics, account, and cloud-sync components; no app network API or external NuGet dependency is present.
- [x] Document build prerequisites, local data location, offline boundary, and future Store submission steps.

## Verification status

- Debug solution build: passed with 0 warnings and 0 errors.
- Release self-contained x64 MSIX creation: passed; package contains the app executable and `resources.pri`, uses the x64 development identity, and does not declare `internetClient`.
- Source/config review: no app networking API, telemetry/analytics component, or external NuGet package found. The desktop app is not an OS-enforced network sandbox; Store servicing, Explorer/Shell extensions, and launched default applications may perform their own network activity.
- UI launch and hands-on interaction checks are still pending because the app window could not be visually inspected in this environment. The generated MSIX is unsigned and is not a Store submission package.
