# FR-06 File and Folder Drop Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task.

**Goal:** 업무 상세의 연결 항목 영역에 파일·폴더를 드롭해 원본을 복사하지 않고 경로로 연결하고, 연결을 열거나 해제할 수 있게 한다.

**Architecture:** 기존 `TaskReference` 모델과 `ReferenceLauncher`를 유지한다. WPF `FileDrop` 경로를 상세 패널에서 검증해 `WorkItem.Copy()`의 참조 목록에 추가하고, `SaveRequested` 경로로 즉시 저장한다. 중복 경로는 Windows 경로 비교 규칙으로 건너뛰며, 드롭 중인 화면에서 경로가 사라져도 기존 참조 표시를 유지한다.

**Tech Stack:** .NET 8 WPF, `TaskReference`, `ReferenceLauncher`, 기존 `SelectedTaskDetailsPanel.SaveRequested` 저장 흐름.

**Spec:** [`docs/PRD_Tavlo_업데이트.md` FR-06](../../PRD_Tavlo_업데이트.md)

## Global Constraints

- 파일과 폴더는 경로 참조로 저장하며 원본 또는 폴더 내용을 복사하지 않는다.
- 이미 연결된 동일 경로는 중복 추가하지 않는다.
- 경로가 사라져도 연결을 제거하지 않고 사용할 수 없는 상태로 표시한다.
- 연결 해제는 업무 연결만 제거하며 원본 파일·폴더는 변경하지 않는다.
- 파일 열기는 기존 `ReferenceLauncher`의 실행 파일 차단 및 웹 URL 정책을 유지한다.
- 한국어와 영어 모두 드롭 안내와 연결 해제 동작을 현지화한다.

## Review Focus

- 파일·폴더가 섞인 여러 경로를 드롭해도 유효 항목만 정확한 종류와 전체 경로로 저장하는지 확인한다.
- 대소문자 차이 또는 끝 구분자만 다른 경로가 중복 연결되지 않는지 확인한다.
- 업무 데이터 저장이 실패했을 때 현재 목록이 미저장 항목을 성공처럼 보이지 않는지 확인한다.
- 이미 연결된 경로가 이동·삭제되어도 참조와 `Not found` 표시가 유지되는지 확인한다.
- 일반 텍스트, URL, 잘못된 경로 데이터가 파일 드롭으로 잘못 등록되지 않는지 확인한다.

---

### Task 1: 상세 패널 파일·폴더 드롭

**Files:**
- Modify: `src/DeskFlow/Views/SelectedTaskDetailsPanel.xaml`
- Modify: `src/DeskFlow/Views/SelectedTaskDetailsPanel.xaml.cs`
- Modify: `src/DeskFlow/Resources/Strings.resx`
- Modify: `src/DeskFlow/Resources/Strings.en.resx`

**Interfaces:**
- `References_PreviewDragOver` advertises `DragDropEffects.Link` only for a selected task and a `DataFormats.FileDrop` payload.
- `References_Drop` resolves each dropped path to an existing file or directory and records its normalized absolute path in a `TaskReference`.
- A localized hint inside the existing references section tells users to drop files or folders there.

- [x] **Step 1: Add the localized drop target and hint** to the existing references card. Keep it within the card so unrelated detail fields do not accept drops.
- [x] **Step 2: Parse file-drop paths** into `TaskReferenceKind.File` or `TaskReferenceKind.Folder`, using the full path as `Location` and the file/folder name as the initial `Description`. Ignore unsupported, missing, and invalid paths without changing task data.

### Task 2: Immediate save, duplicate handling, and unlink

**Files:**
- Modify: `src/DeskFlow/Views/SelectedTaskDetailsPanel.xaml`
- Modify: `src/DeskFlow/Views/SelectedTaskDetailsPanel.xaml.cs`

**Interfaces:**
- `References_Drop` copies the selected task, adds only paths not already present, updates `ModifiedAt`, and persists once through `SaveRequested`.
- `UnlinkReferenceButton_Click` removes only the selected `TaskReference.Id` from a copied task and uses the same save callback.
- A failed save leaves the current reference list untouched.

- [x] **Step 1: Normalize and deduplicate paths** with `Path.GetFullPath`, trimmed directory separators, and `StringComparer.OrdinalIgnoreCase`; preserve existing references and other `WorkItem` fields.
- [x] **Step 2: Save accepted additions once per drop** through `SaveRequested`, after pending inline edits commit; do not save if there are no new valid paths.
- [x] **Step 3: Add a localized unlink action** to each rendered reference row. Remove only the link from a copied task, preserve the original file/folder, and let save failure retain the current UI list.

### Task 3: Verification and commit

**Files:**
- Review only the staged files from Tasks 1–2.

- [x] **Step 1: Build DeskFlow** with `dotnet build src/DeskFlow/DeskFlow.csproj --no-restore -p:UseAppHost=false -p:BaseOutputPath=bin/codex-verification/`.
- [x] **Step 2: Run `git diff --check` and inspect the staged diff**; stage only the plan and FR-06 source/resource files.
- [ ] **Step 3: Commit** with subject `feat : 업무 상세 파일·폴더 경로 드롭 연결` and a body describing path-only storage, duplicate filtering, localized drop guidance, and unlink behavior.
