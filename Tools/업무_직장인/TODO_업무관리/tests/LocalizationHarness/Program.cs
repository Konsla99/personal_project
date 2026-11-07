using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Reflection;
using DeskFlow.Models;
using DeskFlow.Services;
using DeskFlow.Views;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        try
        {
            LegacySettingsDefaultToKorean();
            SelectedLanguagePersistsWithoutChangingPanelSettings();
            InvalidLanguageFallsBackToKorean();
            RuntimeLanguageSwitchUpdatesExistingUi();
            LanguageSelectorLabelIsLowercaseInBothLanguages();
            WorkspaceHeaderUsesSelectedLanguage();
            FilterOptionsExposeUserFacingLabels();
            BoardQuickAddPreselectsColumnStatus();
            BoardQuickAddRequiresSameColumnBackgroundClick();
            BuiltInLabelsTranslateWithoutChangingCustomData();
            WorkItemDisplayLabelsUseSelectedLanguageWithoutChangingStoredStatus();
            WorkItemTypeDisplayLabelTranslatesWithoutChangingStoredType();
            WorkspaceJsonBackupAndRestorePreservesData();
            Console.WriteLine("All localization, board quick-add, and workspace data checks passed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    private static void LegacySettingsDefaultToKorean()
    {
        var path = TemporarySettingsPath();
        try
        {
            File.WriteAllText(path, """{"IsWorkspaceContextPanelCollapsed":true,"IsTaskDetailsPanelCollapsed":false}""");
            var settings = new JsonUserInterfaceSettingsStore(path).Load();

            Assert(settings.LanguageCode == "ko", "Legacy settings should default to Korean.");
            Assert(settings.IsWorkspaceContextPanelCollapsed, "Legacy panel settings should be retained.");
        }
        finally
        {
            DeleteSettingsFiles(path);
        }
    }

    private static void SelectedLanguagePersistsWithoutChangingPanelSettings()
    {
        var path = TemporarySettingsPath();
        try
        {
            var store = new JsonUserInterfaceSettingsStore(path);
            store.Save(new UserInterfaceSettings
            {
                LanguageCode = "en",
                IsWorkspaceContextPanelCollapsed = true,
                IsTaskDetailsPanelCollapsed = false
            });

            var reloaded = new JsonUserInterfaceSettingsStore(path).Load();
            Assert(reloaded.LanguageCode == "en", "The selected language should persist.");
            Assert(reloaded.IsWorkspaceContextPanelCollapsed, "Language saving should retain the workspace panel setting.");
            Assert(!reloaded.IsTaskDetailsPanelCollapsed, "Language saving should retain the details panel setting.");
        }
        finally
        {
            DeleteSettingsFiles(path);
        }
    }

    private static void InvalidLanguageFallsBackToKorean()
    {
        var path = TemporarySettingsPath();
        try
        {
            File.WriteAllText(path, """{"LanguageCode":"fr"}""");
            Assert(new JsonUserInterfaceSettingsStore(path).Load().LanguageCode == "ko",
                "Unsupported language codes should fall back to Korean.");
        }
        finally
        {
            DeleteSettingsFiles(path);
        }
    }

    private static void RuntimeLanguageSwitchUpdatesExistingUi()
    {
        var app = new DeskFlow.App();
        app.InitializeComponent();
        LocalizationService.ApplyLanguage("ko");
        var text = new TextBlock();
        BindingOperations.SetBinding(text, TextBlock.TextProperty, new Binding("[L_언어]")
        {
            Source = LocalizationService.Current,
            Mode = BindingMode.OneWay
        });
        Assert(text.Text == "언어", "Korean resources should be selected.");

        LocalizationService.ApplyLanguage("en");
        Assert(text.Text == "Language", "Existing controls should update when the language changes.");
        Assert(LocalizationService.GetText("언어") == "Language", "Code lookups should use the selected language.");
        Assert(LocalizationService.Get("L_언어_선택") == "Choose language",
            "The language selector should have an English accessibility label.");
        Assert(LocalizationService.Format("Calendar_PeriodTaskCount", 3) == "3 tasks in range",
            "Calendar counts should format in the selected language.");
        var saveError = LocalizationService.Format("Settings_SaveFailed", "disk full");
        var normalizedSaveError = saveError.Replace("\r\n", "\n");
        Assert(normalizedSaveError == "Could not save. Please try again.\n\ndisk full",
            "Save errors should format in the selected language.");
        Assert(LocalizationService.GetErrorText("지원하지 않는 백업 버전입니다: 2")
                == "Unsupported backup version: 2",
            "Dynamic backup errors should format in the selected language.");
        Assert(LocalizationService.GetErrorText(
                    "데이터 파일을 읽는 중 문제가 발생했습니다. 파일 위치: C:\\data\\workspace.json")
                == "Could not read the data file. Location: C:\\data\\workspace.json",
            "Dynamic data file errors should preserve the path and use the selected language.");
    }

    private static void LanguageSelectorLabelIsLowercaseInBothLanguages()
    {
        LocalizationService.ApplyLanguage("ko");
        Assert(LocalizationService.Get("Ui_Language") == "language",
            "The language selector label should be lowercase English in Korean UI.");

        LocalizationService.ApplyLanguage("en");
        Assert(LocalizationService.Get("Ui_Language") == "language",
            "The language selector label should remain lowercase English in English UI.");
    }

    private static void WorkspaceHeaderUsesSelectedLanguage()
    {
        LocalizationService.ApplyLanguage("ko");
        Assert(LocalizationService.Get("L_WORKSPACE") == "작업 공간",
            "The workspace heading should be Korean when Korean is selected.");

        LocalizationService.ApplyLanguage("en");
        Assert(LocalizationService.Get("L_WORKSPACE") == "WORKSPACE",
            "The workspace heading should be English when English is selected.");
    }

    private static void FilterOptionsExposeUserFacingLabels()
    {
        var statusOptionType = typeof(DeskFlow.MainWindow).GetNestedType(
            "StatusFilterOption", BindingFlags.NonPublic)!;
        var statusConstructor = statusOptionType.GetConstructors(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Single(constructor => constructor.GetParameters().Length == 3);
        var statusOption = statusConstructor.Invoke(
            new object?[] { WorkStatus.InProgress, "In progress", Brushes.Transparent });
        Assert((statusOptionType.GetProperty("DisplayName")?.GetValue(statusOption) as string) == "In progress",
            "The status filter template should resolve its display name.");

        var filterOptionType = typeof(DeskFlow.MainWindow).GetNestedType(
            "FilterOption", BindingFlags.NonPublic)!;
        var filterConstructor = filterOptionType.GetConstructors(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Single(constructor => constructor.GetParameters().Length == 2);
        var filterOption = filterConstructor.Invoke(new object?[] { "회의", "Meeting" });
        Assert(filterOption.ToString() == "Meeting",
            "A selected filter should show its localized display name instead of the record type.");
    }

    private static void BoardQuickAddPreselectsColumnStatus()
    {
        var constructor = typeof(WorkItemEditorWindow).GetConstructors()
            .FirstOrDefault(candidate => candidate.GetParameters().Any(parameter => parameter.Name == "initialStatusId"));
        if (constructor is null)
            throw new InvalidOperationException("The work item editor should accept the status of the clicked board column.");

        var workspace = new WorkspaceData();
        var editor = (WorkItemEditorWindow)constructor.Invoke(
            new object?[] { workspace, null, null, WorkStatus.Waiting });
        try
        {
            var statusCombo = typeof(WorkItemEditorWindow).GetField("StatusCombo",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(editor) as ComboBox;
            Assert(editor.Result.Status == WorkStatus.Waiting,
                "A board quick-add draft should use the clicked status.");
            Assert(statusCombo?.SelectedValue as string == WorkStatus.Waiting,
                "The work item editor should show the clicked status as selected.");
            Assert(workspace.WorkItems.Count == 0,
                "Opening or canceling a board quick-add draft should not persist a work item.");
        }
        finally
        {
            editor.Close();
        }
    }

    private static void BoardQuickAddRequiresSameColumnBackgroundClick()
    {
        var statuses = TaskStatusDefinition.CreateDefaults().ToList();
        var existingItem = new WorkItem { Title = "Existing task", Status = WorkStatus.NotStarted };
        existingItem.BindStatusDefinition(statuses);
        var board = new BoardView();
        board.SetItems([existingItem], [existingItem], statuses, displayDepth: 0);
        board.Measure(new Size(1200, 800));
        board.Arrange(new Rect(0, 0, 1200, 800));
        board.UpdateLayout();

        var lists = FindVisualChildren<ListBox>(board).ToList();
        Assert(lists.Count == statuses.Count, "The board should create one task list for each status.");
        var notStartedList = lists.Single(list =>
            (list.DataContext as BoardView.StatusColumn)?.Status.Id == WorkStatus.NotStarted);
        var waitingList = lists.Single(list =>
            (list.DataContext as BoardView.StatusColumn)?.Status.Id == WorkStatus.Waiting);
        var completedList = lists.Single(list =>
            (list.DataContext as BoardView.StatusColumn)?.Status.Id == WorkStatus.Completed);
        var addedStatuses = new List<string>();
        board.AddWorkItemRequested += addedStatuses.Add;

        RaiseMouseButton(notStartedList, UIElement.PreviewMouseLeftButtonDownEvent);
        RaiseMouseButton(notStartedList, UIElement.PreviewMouseLeftButtonUpEvent);
        Assert(addedStatuses.SequenceEqual([WorkStatus.NotStarted]),
            "A press and release on a status-column background should request quick add for that status.");

        addedStatuses.Clear();
        var card = notStartedList.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
        Assert(card is not null, "The existing task should have a realized board card.");
        RaiseMouseButton(card!, UIElement.PreviewMouseLeftButtonDownEvent);
        RaiseMouseButton(card!, UIElement.PreviewMouseLeftButtonUpEvent);
        Assert(addedStatuses.Count == 0, "Clicking a task card should not request quick add.");

        RaiseMouseButton(waitingList, UIElement.PreviewMouseLeftButtonDownEvent);
        RaiseMouseButton(completedList, UIElement.PreviewMouseLeftButtonUpEvent);
        Assert(addedStatuses.Count == 0, "Releasing outside the pressed status column should not request quick add.");
    }

    private static void RaiseMouseButton(UIElement target, RoutedEvent routedEvent)
    {
        var args = new System.Windows.Input.MouseButtonEventArgs(
            System.Windows.Input.Mouse.PrimaryDevice,
            Environment.TickCount,
            System.Windows.Input.MouseButton.Left)
        {
            RoutedEvent = routedEvent,
            Source = target
        };
        target.RaiseEvent(args);
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match)
                yield return match;
            foreach (var descendant in FindVisualChildren<T>(child))
                yield return descendant;
        }
    }

    private static void BuiltInLabelsTranslateWithoutChangingCustomData()
    {
        var builtInStatus = new TaskStatusDefinition
        {
            Id = WorkStatus.InProgress,
            Name = "진행 중"
        };
        var customStatus = new TaskStatusDefinition { Id = "custom-review", Name = "검토 대기" };

        LocalizationService.ApplyLanguage("en");

        Assert(LocalizationService.GetStatusDisplayName(builtInStatus) == "In progress",
            "Built-in status labels should be translated by stable status ID.");
        Assert(builtInStatus.DisplayName == "In progress",
            "Status controls should expose the localized display label.");
        Assert(builtInStatus.Id == WorkStatus.InProgress && builtInStatus.Name == "진행 중",
            "Translating a built-in status should not change its stored identity or name.");
        Assert(LocalizationService.GetStatusDisplayName(customStatus) == "검토 대기",
            "Custom status names should remain unchanged.");
        Assert(LocalizationService.GetWorkTypeDisplayName("회의") == "Meeting",
            "Built-in work types should be translated for display.");
        Assert(LocalizationService.GetWorkTypeDisplayName("팀 검토") == "팀 검토",
            "Custom work types should remain unchanged.");
    }

    private static void WorkItemDisplayLabelsUseSelectedLanguageWithoutChangingStoredStatus()
    {
        var item = new WorkItem
        {
            Status = WorkStatus.InProgress
        };
        item.BindStatusDefinition(TaskStatusDefinition.CreateDefaults());

        LocalizationService.ApplyLanguage("en");

        Assert(item.StatusLabel == "In progress", "Work item status labels should follow the selected language.");
        Assert(item.Status == WorkStatus.InProgress, "Translating a status label should not change the stored status ID.");
    }

    private static void WorkItemTypeDisplayLabelTranslatesWithoutChangingStoredType()
    {
        var item = new WorkItem { Type = "회의" };

        LocalizationService.ApplyLanguage("en");

        Assert(item.TypeDisplay == "Meeting", "Built-in work types should use the selected language in work item views.");
        Assert(item.Type == "회의", "Translating a work type should not change its stored value.");
        Assert(item.DueLabel == "No due date", "Empty due dates should follow the selected language.");

        var child = new WorkItem { Status = WorkStatus.Completed };
        child.BindStatusDefinition(TaskStatusDefinition.CreateDefaults());
        item.Children.Add(child);
        Assert(item.ProgressLabel == "1/1 subtasks complete",
            "Subtask progress should follow the selected language.");
    }

    private static void WorkspaceJsonBackupAndRestorePreservesData()
    {
        var defaultStore = new JsonWorkspaceStore();
        var pathField = typeof(JsonWorkspaceStore).GetField("_path", BindingFlags.NonPublic | BindingFlags.Instance);
        var defaultPath = pathField?.GetValue(defaultStore) as string;
        var expectedPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DeskFlow", "workspace.json");
        Assert(defaultPath is not null && Path.GetFullPath(defaultPath) == Path.GetFullPath(expectedPath),
            "Workspace data should use the per-user DeskFlow LocalApplicationData path.");

        var root = Path.Combine(Path.GetTempPath(), $"tavlo-workspace-roundtrip-{Guid.NewGuid():N}");
        var workspacePath = Path.Combine(root, "app-data", "workspace.json");
        var backupPath = Path.Combine(root, "backup", "workspace.json");

        try
        {
            var workspace = new WorkspaceData();
            var item = new WorkItem
            {
                Title = "임시 검증 업무",
                Detail = "- [ ] Markdown 메모 보존",
                Status = WorkStatus.InProgress
            };
            item.Labels.Add("임시 검증");
            item.References.Add(new TaskReference
            {
                Kind = TaskReferenceKind.Web,
                Description = "검증 링크",
                Location = "https://example.com/tavlo"
            });
            workspace.WorkItems.Add(item);

            var store = new JsonWorkspaceStore(workspacePath);
            store.Save(workspace);
            var loaded = store.Load();

            Assert(loaded.WorkItems.Single().Detail == item.Detail,
                "Workspace save/load should preserve Markdown details.");
            Assert(loaded.WorkItems.Single().References.Single().Location == "https://example.com/tavlo",
                "Workspace save/load should preserve references.");

            WorkspaceTransferService.ExportJson(backupPath, loaded);
            var restored = WorkspaceTransferService.ImportJson(backupPath);

            Assert(restored.WorkItems.Single().Title == item.Title,
                "JSON restore should preserve task titles.");
            Assert(restored.WorkItems.Single().Detail == item.Detail,
                "JSON restore should preserve Markdown details.");
            Assert(restored.WorkItems.Single().Labels.Single() == "임시 검증",
                "JSON restore should preserve labels.");
            Assert(restored.WorkItems.Single().References.Single().Location == "https://example.com/tavlo",
                "JSON restore should preserve references.");
            Assert(!File.Exists(workspacePath + ".tmp") && !File.Exists(backupPath + ".tmp"),
                "Atomic JSON saves should not leave temporary files.");
        }
        finally
        {
            var tempRoot = Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)
                           + Path.DirectorySeparatorChar;
            var resolvedRoot = Path.GetFullPath(root);
            if (!resolvedRoot.StartsWith(tempRoot, StringComparison.OrdinalIgnoreCase)
                || !Path.GetFileName(resolvedRoot).StartsWith("tavlo-workspace-roundtrip-", StringComparison.Ordinal))
                throw new InvalidOperationException("Refusing to remove a path outside the generated temporary test folder.");

            if (Directory.Exists(resolvedRoot))
                Directory.Delete(resolvedRoot, recursive: true);
        }
    }

    private static string TemporarySettingsPath()
        => Path.Combine(Path.GetTempPath(), $"tavlo-ui-settings-{Guid.NewGuid():N}.json");

    private static void DeleteSettingsFiles(string path)
    {
        if (File.Exists(path))
            File.Delete(path);
        if (File.Exists(path + ".tmp"))
            File.Delete(path + ".tmp");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
