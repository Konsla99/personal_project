# DeskFlow Implementation Plan

> **For agentic workers:** Implement the tasks in order in this session. Each feature step ends with a build check and a scoped commit. Automated tests are outside this task's verification scope.

**Goal:** Build a usable, local-first Windows TODO app with calendar, task hierarchy, colored deadline stages, board views, references, and data export.

**Architecture:** A C# WPF desktop app uses a small observable workspace model and `System.Text.Json` persistence. Calendar, hierarchy, board, filters, and user-added view tabs operate on the same local workspace data.

**Tech Stack:** .NET 8 WPF, C#, `System.Text.Json`, Windows file/folder dialogs, no third-party or paid API dependencies.

**Spec:** `docs/superpowers/specs/2026-10-08-deskflow-design.md`

## Global Constraints

- No paid APIs, accounts, cloud sync, or app server.
- Store distribution target is MSIX; a WPF app still needs a Windows Application Packaging Project and Partner Center configuration.
- Use the installed .NET 8 SDK for this buildable MVP; upgrade to a supported .NET LTS before Store submission.
- Local files are referenced by user-selected paths and are never copied or modified by the app.
- Do not execute shell commands or scripts through task references; open files, folders, and `http`/`https` links through their normal Windows handlers.
- After each feature increment, run `dotnet build DeskFlow.sln` and commit only files under this project folder.
- Do not add or run automated tests in this task.

## Review Focus

- Invalid or truncated workspace JSON must not be overwritten during load failure.
- A due date before today is overdue only for incomplete tasks; no due date, today's date, and completed tasks have distinct expected states.
- A task cannot be its own parent or a descendant of itself.
- A missing file or folder reference must remain attached to the task and support relinking.
- A malformed JSON restore must leave the current workspace intact; CSV output must remain readable with Korean text and quoted delimiters.

---

### Task 1: Buildable local CRUD MVP

**Files:**
- Create: `DeskFlow.sln`
- Create: `src/DeskFlow/DeskFlow.csproj`
- Create: `src/DeskFlow/App.xaml`, `src/DeskFlow/App.xaml.cs`
- Create: `src/DeskFlow/Models/WorkspaceData.cs`, `src/DeskFlow/Models/WorkItem.cs`, `src/DeskFlow/Models/WorkStatus.cs`
- Create: `src/DeskFlow/Services/JsonWorkspaceStore.cs`
- Create: `src/DeskFlow/MainWindow.xaml`, `src/DeskFlow/MainWindow.xaml.cs`
- Create: `src/DeskFlow/Views/WorkItemEditorWindow.xaml`, `src/DeskFlow/Views/WorkItemEditorWindow.xaml.cs`
- Modify: `README.md`

**Interfaces:**
- `JsonWorkspaceStore.Load()` returns a `WorkspaceData`; a missing file returns a new workspace, while parse/read errors preserve the source file and report an error.
- `JsonWorkspaceStore.Save(WorkspaceData)` atomically replaces the JSON workspace file.
- `WorkItem` owns an immutable `Guid Id`, title, detail, status, type, and optional start/due dates.

- [x] Create the WPF solution and window shell.
- [x] Add work item create/edit/delete and status selection.
- [x] Persist workspace JSON under `%LOCALAPPDATA%\DeskFlow\workspace.json` with temporary-file replacement.
- [x] Document build and launch commands.
- [x] Run `dotnet build DeskFlow.sln`; expected exit code 0.
- [x] Commit as `feat : 업무 CRUD 및 로컬 저장 MVP`.

### Task 2: Calendar, hierarchy list, board, and filters

**Files:**
- Create: `src/DeskFlow/Models/ViewTab.cs`
- Create: `src/DeskFlow/Models/TaskLabel.cs`
- Create: `src/DeskFlow/Views/CalendarView.xaml`, `src/DeskFlow/Views/CalendarView.xaml.cs`
- Create: `src/DeskFlow/Views/DashboardView.xaml`, `src/DeskFlow/Views/DashboardView.xaml.cs`
- Create: `src/DeskFlow/Views/TaskListView.xaml`, `src/DeskFlow/Views/TaskListView.xaml.cs`
- Create: `src/DeskFlow/Views/BoardView.xaml`, `src/DeskFlow/Views/BoardView.xaml.cs`
- Modify: `src/DeskFlow/Models/WorkspaceData.cs`, `src/DeskFlow/Models/WorkItem.cs`, `src/DeskFlow/MainWindow.xaml`, `src/DeskFlow/MainWindow.xaml.cs`, `src/DeskFlow/Views/WorkItemEditorWindow.xaml`, `src/DeskFlow/Views/WorkItemEditorWindow.xaml.cs`

**Interfaces:**
- `WorkspaceData` contains work items, available types, labels, and user-created view tabs.
- A view tab stores a title, `Calendar`/`Dashboard`/`List`/`Board` kind, and its own status/type/label/due filters.
- All views consume the same workspace and apply the same filter rules.

- [x] Make the monthly calendar the first view.
- [x] Add a dashboard with due-date counts and recently modified tasks.
- [x] Add top-level task list with expandable children and due-date sorting.
- [x] Add a status-column board and `+ 탭` for saved custom views.
- [x] Add user-managed work types, colored labels, and combined filters.
- [x] Run `dotnet build DeskFlow.sln`; expected exit code 0.
- [x] Commit as `feat : 캘린더·목록·카드뷰 및 필터 추가`.

### Task 3: Subtasks, overdue state, and colored deadline phases

**Files:**
- Create: `src/DeskFlow/Models/DeadlinePhase.cs`
- Modify: `src/DeskFlow/Models/WorkItem.cs`, `src/DeskFlow/Views/WorkItemEditorWindow.xaml`, `src/DeskFlow/Views/WorkItemEditorWindow.xaml.cs`, `src/DeskFlow/Views/CalendarView.xaml.cs`, `src/DeskFlow/Views/TaskListView.xaml.cs`, `src/DeskFlow/Views/BoardView.xaml.cs`

**Interfaces:**
- A work item has optional `ParentId`, child progress counts, and multiple `DeadlinePhase` entries.
- `DeadlinePhase` contains a name, inclusive start/end dates, and a color value.
- `WorkItem.IsOverdue(DateOnly today)` is true only when the item is incomplete and its due date is before today.
- `CompletedAt` records when an item changes to completed.

- [x] Add and edit subtasks; prevent parent cycles.
- [x] Collapse child tasks in the list by default and calculate parent completion progress.
- [x] Sort by due date and show overdue items distinctly in each view.
- [x] Add/edit multiple named date ranges and colors per task; show the selected phase in calendar and details.
- [x] Record completion dates.
- [x] Run `dotnet build DeskFlow.sln`; expected exit code 0.
- [x] Commit as `feat : 하위업무와 색상 기한 단계 추가`.

### Task 4: File, folder, and web references

**Files:**
- Create: `src/DeskFlow/Models/TaskReference.cs`
- Modify: `src/DeskFlow/Models/WorkItem.cs`, `src/DeskFlow/Views/WorkItemEditorWindow.xaml`, `src/DeskFlow/Views/WorkItemEditorWindow.xaml.cs`

**Interfaces:**
- A task reference has kind (`File`, `Folder`, `Web`), location, and display description.
- File and folder pickers store the chosen path only; `OpenReference` launches a selected file, folder, or validated HTTP(S) address with the Windows default handler.

- [x] Add multiple references per task and normal open behavior.
- [x] Display missing local paths and allow the user to relink them.
- [x] Run `dotnet build DeskFlow.sln`; expected exit code 0.
- [x] Commit as `feat : 업무 파일·폴더·링크 연결 추가`.

### Task 5: Workspace backup, restore, and CSV export

**Files:**
- Create: `src/DeskFlow/Services/WorkspaceTransferService.cs`
- Modify: `src/DeskFlow/MainWindow.xaml`, `src/DeskFlow/MainWindow.xaml.cs`, `src/DeskFlow/Services/JsonWorkspaceStore.cs`

**Interfaces:**
- `ExportJson(path, workspace)` writes the full workspace; `ImportJson(path)` validates before replacing it.
- `ExportCsv(path, workspace)` writes UTF-8 CSV with proper field escaping and excludes file contents.

- [x] Add Save As JSON, validated JSON restore, and CSV export menu actions.
- [x] Keep the current workspace intact when the selected restore file is invalid.
- [x] Run `dotnet build DeskFlow.sln`; expected exit code 0.
- [x] Commit as `feat : JSON 백업·복원 및 CSV 내보내기 추가`.

### Task 6: Store notes, README, and follow-up TODO

**Files:**
- Modify: `README.md`
- Create: `TODO.md`
- Create: `docs/store-packaging.md`

- [x] Document the final feature set, local data location, build command, MSIX packaging prerequisites, and current unverified Store steps.
- [x] Create a follow-up TODO for .NET LTS upgrade, MSIX package/certification and Store submission, and ad API review after core feature work.
- [x] Run `dotnet build DeskFlow.sln`; expected exit code 0.
- [x] Commit as `docs : Store 배포와 후속 작업 TODO 정리`.
