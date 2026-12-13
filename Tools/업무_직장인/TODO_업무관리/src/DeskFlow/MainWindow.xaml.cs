using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;
using DeskFlow.Models;
using DeskFlow.Services;
using DeskFlow.Views;

namespace DeskFlow;

public partial class MainWindow : Window
{
    private readonly JsonWorkspaceStore _store = new();
    private readonly JsonUserInterfaceSettingsStore _userSettingsStore = new();
    private readonly StartupRegistrationService _startupRegistrationService = new();
    private UserInterfaceSettings _userSettings = new();
    private WorkspaceData _workspace;
    private readonly List<ViewEntry> _views = [];
    private bool _initializing = true;
    private bool _updatingNavigation;
    private ViewEntry? _activeEntry;
    private ManagementView? _managementView;

    private sealed record ViewEntry(ITaskView View, ViewTab Definition, bool IsDefault);
    private sealed record StatusFilterOption(string? Id, string DisplayName, Brush ColorBrush);
    private sealed record FilterOption(string? Value, string DisplayName)
    {
        public override string ToString() => DisplayName;
    }

    public MainWindow()
    {
        _userSettings = _userSettingsStore.Load();
        LocalizationService.ApplyLanguage(_userSettings.LanguageCode);
        InitializeComponent();
        LanguageComboBox.SelectedValue = _userSettings.LanguageCode;
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(LocalizationService.Current.Culture.IetfLanguageTag);
        ApplyPanelLayout();
        ContextPanel.CollapseRequested += (_, _) => UpdatePanelLayout(
            _userSettings with { IsWorkspaceContextPanelCollapsed = true });
        TaskDetailsPanel.CollapseRequested += (_, _) => UpdatePanelLayout(
            _userSettings with { IsTaskDetailsPanelCollapsed = true });
        TaskDetailsPanel.SaveRequested = item => TryCommitWorkItem(item, Array.Empty<WorkItem>(), isNew: false);
        TaskDetailsPanel.SubtaskEditRequested = EditWorkItem;
        _workspace = _store.Load();
        _workspace.BindStatusDefinitions();
        BuildViewTabs();
        RefreshSavedViews();
        RefreshFilterOptions();
        RefreshViews();
        ActivateDefaultView(TaskViewKind.Calendar);
    }

    private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || LanguageComboBox.SelectedValue is not string languageCode)
            return;

        var normalized = string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ko";
        if (_userSettings.LanguageCode == normalized)
            return;

        _userSettings = _userSettings with { LanguageCode = normalized };
        LocalizationService.ApplyLanguage(normalized);
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(LocalizationService.Current.Culture.IetfLanguageTag);
        RefreshLocalizedUi();

        try
        {
            _userSettingsStore.Save(_userSettings);
        }
        catch (Exception ex)
        {
            var message = LocalizationService.Format(
                "Settings_LanguageSaveFailed",
                LocalizationService.GetErrorText(ex.Message));
            MessageBox.Show(this, message, LocalizationService.GetText("설정 저장 오류"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RefreshLocalizedUi()
    {
        if (IsManagementActive())
        {
            PageTitleText.Text = LocalizationService.GetText("분류 관리");
            PageDescriptionText.Text = LocalizationService.GetText("업무 유형·상태·라벨을 추가하고 연결된 업무에 적용합니다.");
            _managementView?.RefreshLocalizedText();
        }
        else if (_activeEntry is not null)
        {
            PageTitleText.Text = GetViewTitle(_activeEntry);
            PageDescriptionText.Text = GetViewDescription(_activeEntry);
        }

        RefreshSavedViews();
        RefreshFilterOptions();
        RefreshViews();
        TaskDetailsPanel.RefreshLocalizedText();
    }

    private void ExpandContextPanelButton_Click(object sender, RoutedEventArgs e)
        => UpdatePanelLayout(_userSettings with { IsWorkspaceContextPanelCollapsed = false });

    private void ExpandTaskDetailsPanelButton_Click(object sender, RoutedEventArgs e)
        => UpdatePanelLayout(_userSettings with { IsTaskDetailsPanelCollapsed = false });

    private void UpdatePanelLayout(UserInterfaceSettings settings)
    {
        _userSettings = settings;
        ApplyPanelLayout();
        SavePanelSettings();
    }

    private void TaskDetailsPanelSplitter_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (_userSettings.IsTaskDetailsPanelCollapsed)
            return;

        _userSettings = _userSettings with
        {
            TaskDetailsPanelWidth = Math.Clamp(
                TaskDetailsPanelColumn.ActualWidth,
                UserInterfaceSettings.MinimumTaskDetailsPanelWidth,
                UserInterfaceSettings.MaximumTaskDetailsPanelWidth)
        };
        SavePanelSettings();
    }

    private void SavePanelSettings()
    {
        try
        {
            _userSettingsStore.Save(_userSettings);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                LocalizationService.Format(
                    "Settings_PanelSaveFailed",
                LocalizationService.GetErrorText(ex.Message)),
                LocalizationService.GetText("설정 저장 오류"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ApplyPanelLayout()
    {
        var contextPanelCollapsed = _userSettings.IsWorkspaceContextPanelCollapsed;
        var taskDetailsPanelCollapsed = _userSettings.IsTaskDetailsPanelCollapsed;

        ContextPanelColumn.Width = new GridLength(contextPanelCollapsed ? 42 : 252);
        ContextPanel.Visibility = contextPanelCollapsed ? Visibility.Collapsed : Visibility.Visible;
        ExpandContextPanelButton.Visibility = contextPanelCollapsed ? Visibility.Visible : Visibility.Collapsed;

        TaskDetailsPanelColumn.MinWidth = taskDetailsPanelCollapsed
            ? 42
            : UserInterfaceSettings.MinimumTaskDetailsPanelWidth;
        TaskDetailsPanelColumn.MaxWidth = taskDetailsPanelCollapsed
            ? 42
            : UserInterfaceSettings.MaximumTaskDetailsPanelWidth;
        TaskDetailsPanelColumn.Width = new GridLength(taskDetailsPanelCollapsed
            ? 42
            : Math.Clamp(_userSettings.TaskDetailsPanelWidth,
                UserInterfaceSettings.MinimumTaskDetailsPanelWidth,
                UserInterfaceSettings.MaximumTaskDetailsPanelWidth));
        TaskDetailsPanelSplitter.Visibility = taskDetailsPanelCollapsed
            ? Visibility.Collapsed
            : Visibility.Visible;
        TaskDetailsPanel.Visibility = taskDetailsPanelCollapsed ? Visibility.Collapsed : Visibility.Visible;
        ExpandTaskDetailsPanelButton.Visibility = taskDetailsPanelCollapsed ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BuildViewTabs()
    {
        AddView(new ViewTab { Name = "캘린더", Kind = TaskViewKind.Calendar }, isDefault: true);
        AddView(new ViewTab { Name = "대시보드", Kind = TaskViewKind.Dashboard }, isDefault: true);
        AddView(new ViewTab { Name = "업무 목록", Kind = TaskViewKind.List }, isDefault: true);
        AddView(new ViewTab { Name = "카드 보드", Kind = TaskViewKind.Board }, isDefault: true);
        foreach (var viewTab in _workspace.ViewTabs)
            AddView(viewTab, isDefault: false);
    }

    private ViewEntry AddView(ViewTab definition, bool isDefault)
    {
        ITaskView view = definition.Kind switch
        {
            TaskViewKind.Calendar => new CalendarView(),
            TaskViewKind.Board => new BoardView(),
            TaskViewKind.Dashboard => new DashboardView(),
            _ => new TaskListView()
        };

        view.SelectionChanged += SelectionChanged;
        if (view is BoardView boardView)
        {
            boardView.StatusChangeRequested += (item, statusId) => BoardStatusChangeRequested(view, item, statusId);
            boardView.ParentChangeRequested += (item, parent) => BoardParentChangeRequested(view, item, parent);
            boardView.ParentRemovalRequested += (item, statusId) => BoardParentRemovalRequested(view, item, statusId);
            boardView.AddWorkItemRequested += statusId => BoardAddWorkItemRequested(view, statusId);
        }
        var entry = new ViewEntry(view, definition, isDefault);
        _views.Add(entry);
        return entry;
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
        => AddWorkItem();

    private void AddWorkItem(string? initialStatusId = null)
    {
        if (IsManagementActive())
            return;

        var editor = new WorkItemEditorWindow(_workspace, initialStatusId: initialStatusId) { Owner = this };
        if (editor.ShowDialog() != true)
            return;

        TryCommitWorkItem(editor.Result, editor.SubtaskChanges, isNew: true);
    }

    private void EditButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsManagementActive())
            return;

        if (GetSelectedItem() is not WorkItem selected)
            return;

        EditWorkItem(selected);
    }

    private void EditWorkItem(WorkItem selected)
    {
        var current = _workspace.WorkItems.FirstOrDefault(item => item.Id == selected.Id);
        if (current is null)
            return;

        var editor = new WorkItemEditorWindow(_workspace, current) { Owner = this };
        if (editor.ShowDialog() != true)
            return;

        TryCommitWorkItem(editor.Result, editor.SubtaskChanges, isNew: false);
    }

    private void BoardStatusChangeRequested(ITaskView source, WorkItem item, string targetStatusId)
    {
        if (IsManagementActive() || !ReferenceEquals(_activeEntry?.View, source))
            return;

        Dispatcher.BeginInvoke(() => MoveWorkItemToStatus(item, targetStatusId));
    }

    private void BoardAddWorkItemRequested(ITaskView source, string initialStatusId)
    {
        if (IsManagementActive() || !ReferenceEquals(_activeEntry?.View, source))
            return;

        Dispatcher.BeginInvoke(() => AddWorkItem(initialStatusId));
    }

    private void BoardParentChangeRequested(ITaskView source, WorkItem item, WorkItem parent)
    {
        if (IsManagementActive() || !ReferenceEquals(_activeEntry?.View, source))
            return;

        Dispatcher.BeginInvoke(() => MoveWorkItemUnderParent(source, item, parent));
    }

    private void BoardParentRemovalRequested(ITaskView source, WorkItem item, string targetStatusId)
    {
        if (IsManagementActive() || !ReferenceEquals(_activeEntry?.View, source))
            return;

        Dispatcher.BeginInvoke(() => RemoveWorkItemParentAndMoveToStatus(source, item, targetStatusId));
    }

    private void MoveWorkItemUnderParent(ITaskView source, WorkItem item, WorkItem parent)
    {
        if (IsManagementActive() || !ReferenceEquals(_activeEntry?.View, source))
            return;

        var candidate = _workspace.Copy();
        if (!WorkItemHierarchyService.CanReparent(candidate.WorkItems, item.Id, parent.Id))
            return;

        var movedItem = candidate.WorkItems.FirstOrDefault(existing => existing.Id == item.Id);
        if (movedItem is null)
            return;

        movedItem.ParentId = parent.Id;
        movedItem.ModifiedAt = DateTime.Now;
        candidate.BindStatusDefinitions();
        try
        {
            _store.Save(candidate);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                LocalizationService.Format("Settings_SaveFailed",
                    LocalizationService.GetErrorText(ex.Message)),
                LocalizationService.GetText("저장 오류"), MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        _workspace.WorkItems = candidate.WorkItems;
        _workspace.BindStatusDefinitions();
        if (source is BoardView boardView)
            boardView.ExpandItem(parent.Id);
        RefreshFilterOptions();
        RefreshViews();
        if (source is BoardView refreshedBoard)
        {
            refreshedBoard.SetSelectedItem(item.Id);
            UpdateSelectionButtons();
            RefreshContextPanel();
        }
    }

    private void RemoveWorkItemParentAndMoveToStatus(ITaskView source, WorkItem item, string targetStatusId)
    {
        if (IsManagementActive() || !ReferenceEquals(_activeEntry?.View, source))
            return;

        var candidate = _workspace.Copy();
        candidate.BindStatusDefinitions();
        var movedItem = candidate.WorkItems.FirstOrDefault(existing => existing.Id == item.Id);
        var targetStatus = candidate.Statuses.FirstOrDefault(status =>
            status.Id.Equals(targetStatusId, StringComparison.OrdinalIgnoreCase));
        if (movedItem is null || movedItem.ParentId is null || targetStatus is null)
            return;

        var wasCompleted = movedItem.IsCompleted;
        movedItem.ParentId = null;
        movedItem.Status = targetStatus.Id;
        if (!wasCompleted && targetStatus.IsCompleted)
            movedItem.CompletedAt = DateTime.Now;
        else if (wasCompleted && !targetStatus.IsCompleted)
            movedItem.CompletedAt = null;
        movedItem.ModifiedAt = DateTime.Now;
        movedItem.BindStatusDefinition(candidate.Statuses);

        try
        {
            _store.Save(candidate);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                LocalizationService.Format("Settings_SaveFailed",
                    LocalizationService.GetErrorText(ex.Message)),
                LocalizationService.GetText("저장 오류"), MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        _workspace.WorkItems = candidate.WorkItems;
        _workspace.BindStatusDefinitions();
        RefreshFilterOptions();
        RefreshViews();
        if (source is BoardView boardView)
        {
            boardView.SetSelectedItem(item.Id);
            UpdateSelectionButtons();
            RefreshContextPanel();
        }
    }

    private void MoveWorkItemToStatus(WorkItem item, string targetStatusId)
    {
        var current = _workspace.WorkItems.FirstOrDefault(candidate => candidate.Id == item.Id);
        var target = _workspace.Statuses.FirstOrDefault(status =>
            status.Id.Equals(targetStatusId, StringComparison.OrdinalIgnoreCase));
        if (current is null || target is null
            || current.Status.Equals(target.Id, StringComparison.OrdinalIgnoreCase))
            return;

        var wasCompleted = current.IsCompleted;
        current.Status = target.Id;
        if (!wasCompleted && target.IsCompleted)
            current.CompletedAt = DateTime.Now;
        else if (wasCompleted && !target.IsCompleted)
            current.CompletedAt = null;
        current.ModifiedAt = DateTime.Now;
        current.BindStatusDefinition(_workspace.Statuses);
        SaveWorkspace();
        RefreshViews();
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsManagementActive())
            return;

        if (GetSelectedItem() is not WorkItem selected)
            return;

        var answer = MessageBox.Show(this,
            LocalizationService.FormatText("'{0}' 업무를 삭제할까요?", selected.Title),
            LocalizationService.GetText("업무 삭제"),
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
            return;

        _workspace.WorkItems.Remove(selected);
        foreach (var item in _workspace.WorkItems.Where(item => item.ParentId == selected.Id))
            item.ParentId = null;
        SaveWorkspace();
        RefreshViews();
    }

    private void AddViewButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsManagementActive())
            return;

        var dialog = new AddViewTabWindow { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        var definition = new ViewTab
        {
            Name = dialog.ViewName,
            Kind = dialog.ViewKind,
            UseGlobalFilters = false,
            StatusFilter = GetGlobalStatusFilter(),
            TypeFilter = GetGlobalTypeFilter(),
            LabelFilter = GetGlobalLabelFilter(),
            DueFilter = GetGlobalDueFilter()
        };
        _workspace.ViewTabs.Add(definition);
        var entry = AddView(definition, isDefault: false);
        RefreshSavedViews();
        ActivateView(entry);
        SaveWorkspace();
        RefreshViews();
    }

    private void CloseViewButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsManagementActive())
            return;

        if (_activeEntry is not { IsDefault: false } entry)
            return;

        _views.Remove(entry);
        _workspace.ViewTabs.Remove(entry.Definition);
        RefreshSavedViews();
        ActivateDefaultView(TaskViewKind.Calendar);
        SaveWorkspace();
        RefreshViews();
    }

    private void ManagementNavButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsManagementActive())
        {
            RestoreManagementNavigation();
            return;
        }

        ShowManagementPage();
    }

    private void ExportJson_Click(object sender, RoutedEventArgs e)
    {
        if (IsManagementActive())
            return;

        var dialog = new SaveFileDialog
        {
            Title = LocalizationService.GetText("Tavlo JSON 백업 저장"),
            Filter = "Tavlo JSON (*.json)|*.json",
            DefaultExt = ".json",
            AddExtension = true,
            FileName = $"Tavlo-backup-{DateTime.Today:yyyyMMdd}.json"
        };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            WorkspaceTransferService.ExportJson(dialog.FileName, _workspace);
            MessageBox.Show(this, LocalizationService.GetText("업무 데이터를 JSON으로 백업했습니다."),
                LocalizationService.GetText("백업 완료"), MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowTransferError(ex);
        }
    }

    private void ImportJson_Click(object sender, RoutedEventArgs e)
    {
        if (IsManagementActive())
            return;

        var dialog = new OpenFileDialog
        {
            Title = LocalizationService.GetText("Tavlo JSON 백업 선택"),
            Filter = $"Tavlo JSON (*.json)|*.json|{LocalizationService.GetText("모든 파일")} (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
            return;

        if (MessageBox.Show(this,
                LocalizationService.GetText("선택한 백업으로 현재 업무 데이터를 바꿀까요? 먼저 현재 데이터를 JSON 백업하는 것을 권장합니다."),
                LocalizationService.GetText("업무 데이터 복원"), MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        try
        {
            var imported = WorkspaceTransferService.ImportJson(dialog.FileName);
            _store.Save(imported);
            _workspace = imported;
            _activeEntry = null;
            _views.Clear();
            ViewHost.Content = null;
            BuildViewTabs();
            RefreshSavedViews();
            RefreshFilterOptions();
            RefreshViews();
            ActivateDefaultView(TaskViewKind.Calendar);
            MessageBox.Show(this, LocalizationService.GetText("JSON 백업을 복원했습니다."),
                LocalizationService.GetText("복원 완료"), MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowTransferError(ex);
        }
    }

    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        if (IsManagementActive())
            return;

        var dialog = new SaveFileDialog
        {
            Title = LocalizationService.GetText("업무 목록 CSV 저장"),
            Filter = $"{LocalizationService.GetText("CSV 파일")} (*.csv)|*.csv",
            DefaultExt = ".csv",
            AddExtension = true,
            FileName = $"Tavlo-tasks-{DateTime.Today:yyyyMMdd}.csv"
        };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            WorkspaceTransferService.ExportCsv(dialog.FileName, _workspace);
            MessageBox.Show(this, LocalizationService.GetText("업무 목록을 UTF-8 CSV로 내보냈습니다."),
                LocalizationService.GetText("내보내기 완료"), MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            ShowTransferError(ex);
        }
    }

    private void ShowTransferError(Exception ex) => MessageBox.Show(this, LocalizationService.GetErrorText(ex.Message),
        LocalizationService.GetText("데이터 이동 오류"), MessageBoxButton.OK, MessageBoxImage.Error);

    private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initializing)
            RefreshViews();
    }

    private void CalendarNavButton_Click(object sender, RoutedEventArgs e) => NavigateToDefaultView(TaskViewKind.Calendar);
    private void DashboardNavButton_Click(object sender, RoutedEventArgs e) => NavigateToDefaultView(TaskViewKind.Dashboard);
    private void ListNavButton_Click(object sender, RoutedEventArgs e) => NavigateToDefaultView(TaskViewKind.List);
    private void BoardNavButton_Click(object sender, RoutedEventArgs e) => NavigateToDefaultView(TaskViewKind.Board);

    private void SavedViewCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingNavigation || SavedViewCombo.SelectedItem is not ViewTab definition)
            return;

        var entry = _views.FirstOrDefault(view => !view.IsDefault && view.Definition.Id == definition.Id);
        if (entry is not null)
            NavigateToView(entry);
    }

    private void DataMenuButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsManagementActive())
            return;

        if (DataMenuButton.ContextMenu is not { } menu)
            return;
        menu.PlacementTarget = DataMenuButton;
        menu.IsOpen = true;
    }

    private void SettingsMenuButton_Click(object sender, RoutedEventArgs e)
    {
        if (SettingsMenuButton.ContextMenu is not { } menu)
            return;

        menu.PlacementTarget = SettingsMenuButton;
        menu.IsOpen = true;
    }

    private async void SettingsContextMenu_Opened(object sender, RoutedEventArgs e)
    {
        StartupToggleButton.IsChecked = null;
        StartupToggleButton.Content = "…";
        StartupToggleButton.IsEnabled = false;
        StartupStatusTextBlock.Text = LocalizationService.GetText("Startup_StateChecking");
        SetStartupToggleDescription(StartupStatusTextBlock.Text);
        try
        {
            ApplyStartupMenuState(await _startupRegistrationService.GetStateAsync());
        }
        catch (Exception ex) when (ex is not OutOfMemoryException
                                   and not StackOverflowException
                                   and not AccessViolationException)
        {
            StartupToggleButton.IsChecked = null;
            StartupToggleButton.Content = "?";
            StartupToggleButton.IsEnabled = false;
            StartupStatusTextBlock.Text = LocalizationService.GetText("Startup_StateUnknown");
            var errorText = LocalizationService.Format(
                "Startup_StatusReadFailed",
                LocalizationService.GetErrorText(ex.Message));
            SetStartupToggleDescription(StartupStatusTextBlock.Text, errorText);
        }
    }

    private async void StartupToggleButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton toggleButton)
            return;

        var requestedEnabled = toggleButton.IsChecked == true;
        toggleButton.Content = requestedEnabled ? "ON" : "OFF";
        toggleButton.IsEnabled = false;
        StartupStatusTextBlock.Text = LocalizationService.GetText("Startup_StateChanging");
        SetStartupToggleDescription(StartupStatusTextBlock.Text);
        try
        {
            var state = await _startupRegistrationService.SetEnabledAsync(requestedEnabled);
            ApplyStartupMenuState(state);
            if (state.NoticeKey is not null)
            {
                MessageBox.Show(this, LocalizationService.GetText(state.NoticeKey),
                    LocalizationService.GetText("Settings_Title"), MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException
                                   and not StackOverflowException
                                   and not AccessViolationException)
        {
            try
            {
                ApplyStartupMenuState(await _startupRegistrationService.GetStateAsync());
            }
            catch (Exception stateReadException) when (stateReadException is not OutOfMemoryException
                                                       and not StackOverflowException
                                                       and not AccessViolationException)
            {
                toggleButton.IsChecked = null;
                toggleButton.Content = "?";
                toggleButton.IsEnabled = false;
                StartupStatusTextBlock.Text = LocalizationService.GetText("Startup_StateUnknown");
                var errorText = LocalizationService.Format(
                    "Startup_StatusReadFailed",
                    LocalizationService.GetErrorText(stateReadException.Message));
                SetStartupToggleDescription(StartupStatusTextBlock.Text, errorText);
            }

            var message = LocalizationService.Format(
                "Startup_ChangeFailed",
                LocalizationService.GetErrorText(ex.Message));
            MessageBox.Show(this, message, LocalizationService.GetText("설정 저장 오류"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ApplyStartupMenuState(StartupRegistrationState state)
    {
        StartupToggleButton.IsChecked = state.IsEnabled;
        StartupToggleButton.Content = state.IsEnabled ? "ON" : "OFF";
        StartupToggleButton.IsEnabled = state.CanChange;
        StartupStatusTextBlock.Text = LocalizationService.GetText(state.IsEnabled
            ? "Startup_StateOn"
            : "Startup_StateOff");
        var helpText = LocalizationService.GetText(state.IsEnabled
            ? "Startup_ToggleHintOn"
            : "Startup_ToggleHintOff");
        var noticeText = state.NoticeKey is null
            ? null
            : LocalizationService.GetText(state.NoticeKey);
        var accessibleName = $"{LocalizationService.GetText("Startup_RunAtLogin")}, {StartupStatusTextBlock.Text}";
        SetStartupToggleDescription(helpText, noticeText, accessibleName);
    }

    private void SetStartupToggleDescription(string helpText, string? additionalTooltip = null,
        string? accessibleName = null)
    {
        AutomationProperties.SetName(StartupToggleButton,
            accessibleName ?? LocalizationService.GetText("Startup_RunAtLogin"));
        AutomationProperties.SetHelpText(StartupToggleButton, helpText);
        StartupToggleButton.ToolTip = additionalTooltip is null
            ? helpText
            : $"{helpText}{Environment.NewLine}{additionalTooltip}";
    }

    private void SelectionChanged()
    {
        UpdateSelectionButtons();
        RefreshContextPanel();
    }

    private void ActivateDefaultView(TaskViewKind kind)
    {
        var entry = _views.FirstOrDefault(view => view.IsDefault && view.Definition.Kind == kind);
        if (entry is not null)
            ActivateView(entry);
    }

    private void NavigateToDefaultView(TaskViewKind kind)
    {
        var entry = _views.FirstOrDefault(view => view.IsDefault && view.Definition.Kind == kind);
        if (entry is not null)
            NavigateToView(entry);
    }

    private void NavigateToView(ViewEntry entry)
    {
        var wasManagementActive = IsManagementActive();
        var requestedDefinition = entry.Definition;
        var requestedIsDefault = entry.IsDefault;
        if (!TryLeaveManagement())
        {
            RestoreManagementNavigation();
            return;
        }

        if (wasManagementActive)
        {
            entry = _views.FirstOrDefault(candidate => candidate.IsDefault == requestedIsDefault
                && (requestedIsDefault
                    ? candidate.Definition.Kind == requestedDefinition.Kind
                    : candidate.Definition.Id == requestedDefinition.Id)) ?? entry;
        }

        if (IsManagementActive())
        {
            _managementView = null;
            SetManagementMode(false);
        }

        ActivateView(entry);
    }

    private void ShowManagementPage()
    {
        if (!TaskDetailsPanel.CommitPendingChanges())
        {
            RestoreActiveViewNavigation();
            return;
        }

        var view = new ManagementView(_workspace);
        view.SaveRequested += SaveManagementDraft;
        view.CancelRequested += () => view.ResetDraft(_workspace);
        _managementView = view;
        _activeEntry = null;
        ViewHost.Content = view;
        SetManagementMode(true);

        _updatingNavigation = true;
        CalendarNavButton.IsChecked = false;
        DashboardNavButton.IsChecked = false;
        ListNavButton.IsChecked = false;
        BoardNavButton.IsChecked = false;
        ManagementNavButton.IsChecked = true;
        SavedViewCombo.SelectedItem = null;
        CloseViewButton.IsEnabled = false;
        _updatingNavigation = false;

        PageTitleText.Text = LocalizationService.GetText("분류 관리");
        PageDescriptionText.Text = LocalizationService.GetText("업무 유형·상태·라벨을 추가하고 연결된 업무에 적용합니다.");
        UpdateSelectionButtons();
        RefreshContextPanel();
    }

    private void SaveManagementDraft(WorkspaceData draft)
    {
        var previousWorkspace = _workspace;
        _workspace = draft;
        if (!SaveWorkspace())
        {
            _workspace = previousWorkspace;
            return;
        }

        _managementView?.ResetDraft(_workspace);
        _views.Clear();
        BuildViewTabs();
        RefreshSavedViews();
        RefreshFilterOptions();
        RefreshViews();
    }

    private bool TryLeaveManagement()
    {
        var view = _managementView;
        if (!IsManagementActive() || view is null || !view.IsDirty)
            return true;

        var answer = MessageBox.Show(this,
            LocalizationService.GetText("관리 페이지에 저장되지 않은 변경사항이 있습니다.\n\n예 = 저장 후 이동\n아니요 = 변경사항을 버리고 이동\n취소 = 관리 페이지에 머무르기"),
            LocalizationService.GetText("저장되지 않은 변경사항"), MessageBoxButton.YesNoCancel, MessageBoxImage.Warning);
        if (answer == MessageBoxResult.Cancel)
            return false;

        if (answer == MessageBoxResult.No)
        {
            view.ResetDraft(_workspace);
            return true;
        }

        SaveManagementDraft(view.DraftWorkspace);
        return !view.IsDirty;
    }

    private bool IsManagementActive() => _managementView is not null
        && ReferenceEquals(ViewHost.Content, _managementView);

    private void SetManagementMode(bool isActive)
    {
        SavedViewsPanel.Visibility = isActive ? Visibility.Collapsed : Visibility.Visible;
        SavedViewsSeparator.Visibility = isActive ? Visibility.Collapsed : Visibility.Visible;
        FilterPanel.Visibility = isActive ? Visibility.Collapsed : Visibility.Visible;
        AddTaskButton.IsEnabled = !isActive;
        EditButton.IsEnabled = !isActive && GetSelectedItem() is not null;
        DeleteButton.IsEnabled = !isActive && GetSelectedItem() is not null;
        DataMenuButton.IsEnabled = !isActive;
        CloseViewButton.IsEnabled = !isActive && _activeEntry is { IsDefault: false };
    }

    private void RestoreManagementNavigation()
    {
        if (!IsManagementActive())
            return;

        _updatingNavigation = true;
        CalendarNavButton.IsChecked = false;
        DashboardNavButton.IsChecked = false;
        ListNavButton.IsChecked = false;
        BoardNavButton.IsChecked = false;
        ManagementNavButton.IsChecked = true;
        SavedViewCombo.SelectedItem = null;
        _updatingNavigation = false;
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (!IsManagementActive())
            return;

        if (!TryLeaveManagement())
        {
            e.Cancel = true;
            RestoreManagementNavigation();
        }
    }

    private void ActivateView(ViewEntry entry)
    {
        if (!TaskDetailsPanel.CommitPendingChanges())
        {
            RestoreActiveViewNavigation();
            return;
        }

        SetManagementMode(false);
        _activeEntry = entry;
        ViewHost.Content = entry.View;

        _updatingNavigation = true;
        CalendarNavButton.IsChecked = entry.IsDefault && entry.Definition.Kind == TaskViewKind.Calendar;
        DashboardNavButton.IsChecked = entry.IsDefault && entry.Definition.Kind == TaskViewKind.Dashboard;
        ListNavButton.IsChecked = entry.IsDefault && entry.Definition.Kind == TaskViewKind.List;
        BoardNavButton.IsChecked = entry.IsDefault && entry.Definition.Kind == TaskViewKind.Board;
        ManagementNavButton.IsChecked = false;
        SavedViewCombo.SelectedItem = entry.IsDefault ? null : entry.Definition;
        CloseViewButton.IsEnabled = !entry.IsDefault;
        _updatingNavigation = false;

        PageTitleText.Text = GetViewTitle(entry);
        PageDescriptionText.Text = GetViewDescription(entry);
        UpdateSelectionButtons();
        RefreshContextPanel();
    }

    private void RestoreActiveViewNavigation()
    {
        _updatingNavigation = true;
        CalendarNavButton.IsChecked = _activeEntry is { IsDefault: true, Definition.Kind: TaskViewKind.Calendar };
        DashboardNavButton.IsChecked = _activeEntry is { IsDefault: true, Definition.Kind: TaskViewKind.Dashboard };
        ListNavButton.IsChecked = _activeEntry is { IsDefault: true, Definition.Kind: TaskViewKind.List };
        BoardNavButton.IsChecked = _activeEntry is { IsDefault: true, Definition.Kind: TaskViewKind.Board };
        ManagementNavButton.IsChecked = IsManagementActive();
        SavedViewCombo.SelectedItem = _activeEntry is { IsDefault: false } active ? active.Definition : null;
        CloseViewButton.IsEnabled = _activeEntry is { IsDefault: false };
        _updatingNavigation = false;
    }

    private static string GetViewTitle(ViewEntry entry) => entry.IsDefault
        ? LocalizationService.GetText(entry.Definition.Kind switch
        {
            TaskViewKind.Calendar => "캘린더",
            TaskViewKind.Dashboard => "대시보드",
            TaskViewKind.List => "업무 목록",
            TaskViewKind.Board => "카드 보드",
            _ => entry.Definition.Name
        })
        : entry.Definition.Name;

    private static string GetViewDescription(ViewEntry entry) => LocalizationService.GetText(entry.Definition.Kind switch
    {
        TaskViewKind.Calendar => "업무 일정을 월간·주간으로 확인합니다.",
        TaskViewKind.Dashboard => "오늘과 가까운 기한, 최근 변경 업무를 확인합니다.",
        TaskViewKind.List => "기한 순서와 하위 업무 진행 상황을 확인합니다.",
        TaskViewKind.Board => "상태별 카드로 업무를 확인합니다.",
        _ => "저장한 업무 보기입니다."
    });

    private void RefreshSavedViews()
    {
        _updatingNavigation = true;
        var savedViews = _views.Where(view => !view.IsDefault).Select(view => view.Definition).ToList();
        SavedViewCombo.ItemsSource = savedViews;
        SavedViewCombo.Tag = LocalizationService.GetText(savedViews.Count == 0 ? "저장된 뷰 없음" : "저장 뷰 선택");
        SavedViewCombo.IsEnabled = savedViews.Count > 0;
        SavedViewCombo.ToolTip = savedViews.Count == 0
            ? LocalizationService.Get("SavedViews_EmptyTooltip")
            : LocalizationService.GetText("저장한 사용자 정의 뷰를 선택합니다.");
        SavedViewCombo.SelectedItem = _activeEntry is { IsDefault: false } active ? active.Definition : null;
        CloseViewButton.IsEnabled = _activeEntry is { IsDefault: false };
        _updatingNavigation = false;
    }

    private void RefreshContextPanel()
    {
        if (IsManagementActive())
        {
            ContextPanel.SetContext(LocalizationService.GetText("관리"), Array.Empty<WorkItem>(), null);
            TaskDetailsPanel.SetTask(null, _workspace.WorkItems, _workspace.Statuses, _workspace.WorkTypes, _workspace.Labels);
            return;
        }

        if (_activeEntry is null)
        {
            TaskDetailsPanel.SetTask(null, _workspace.WorkItems, _workspace.Statuses, _workspace.WorkTypes, _workspace.Labels);
            return;
        }

        var selectedDate = (_activeEntry.View as CalendarView)?.SelectedDate;
        ContextPanel.SetContext(GetViewTitle(_activeEntry), GetFilteredItems(_activeEntry.Definition),
            selectedDate);
        var selectedItem = _activeEntry.View.SelectedItem;
        var previousTaskId = TaskDetailsPanel.SelectedTaskId;
        if (!TaskDetailsPanel.SetTask(selectedItem, _workspace.WorkItems, _workspace.Statuses, _workspace.WorkTypes, _workspace.Labels)
            && previousTaskId is Guid previousId
            && selectedItem?.Id != previousId)
        {
            _activeEntry.View.SetSelectedItem(previousId);
        }
    }

    private void RefreshFilterOptions()
    {
        _initializing = true;
        var selectedStatus = GetGlobalStatusFilter();
        var statusOptions = new List<StatusFilterOption>
        {
            new(null, LocalizationService.GetText("모든 상태"), Brushes.Transparent)
        };
        statusOptions.AddRange(_workspace.Statuses.Select(status =>
            new StatusFilterOption(status.Id, LocalizationService.GetStatusDisplayName(status), status.ColorBrush)));
        StatusFilterCombo.ItemsSource = statusOptions;
        StatusFilterCombo.SelectedItem = statusOptions.FirstOrDefault(option =>
            string.Equals(option.Id, selectedStatus, StringComparison.OrdinalIgnoreCase)) ?? statusOptions[0];

        var type = GetGlobalTypeFilter();
        var typeOptions = new List<FilterOption>
        {
            new(null, LocalizationService.GetText("모든 유형"))
        };
        typeOptions.AddRange(_workspace.WorkTypes.Select(value =>
            new FilterOption(value, LocalizationService.GetWorkTypeDisplayName(value))));
        TypeFilterCombo.ItemsSource = typeOptions;
        TypeFilterCombo.DisplayMemberPath = nameof(FilterOption.DisplayName);
        TypeFilterCombo.SelectedValuePath = nameof(FilterOption.Value);
        TypeFilterCombo.SelectedItem = typeOptions.FirstOrDefault(option => option.Value == type) ?? typeOptions[0];

        var label = GetGlobalLabelFilter();
        var labelOptions = new List<FilterOption>
        {
            new(null, LocalizationService.GetText("모든 라벨"))
        };
        labelOptions.AddRange(_workspace.Labels.Select(item => new FilterOption(item.Name, item.Name)));
        LabelFilterCombo.ItemsSource = labelOptions;
        LabelFilterCombo.DisplayMemberPath = nameof(FilterOption.DisplayName);
        LabelFilterCombo.SelectedValuePath = nameof(FilterOption.Value);
        LabelFilterCombo.SelectedItem = labelOptions.FirstOrDefault(option => option.Value == label) ?? labelOptions[0];

        SubtaskDepthCombo.SelectedItem = SubtaskDepthCombo.Items
            .OfType<ComboBoxItem>()
            .FirstOrDefault(item => item.Tag?.ToString() == _workspace.SubtaskDisplayDepth.ToString());
        _initializing = false;
    }

    private void RefreshViews()
    {
        _workspace.BindStatusDefinitions();
        var allItems = _workspace.WorkItems.ToList();
        WorkItemHierarchyService.RebuildChildren(allItems);
        foreach (var item in _workspace.WorkItems)
        {
            item.LabelBadges.Clear();
            foreach (var name in item.Labels)
            {
                var label = _workspace.Labels.FirstOrDefault(candidate =>
                    candidate.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase));
                if (label is not null)
                    item.LabelBadges.Add(label);
            }
        }
        foreach (var entry in _views)
            entry.View.SetItems(allItems, GetFilteredItems(entry.Definition), _workspace.Statuses,
                _workspace.SubtaskDisplayDepth);
        UpdateSelectionButtons();
        RefreshContextPanel();
    }

    private void SubtaskDepthCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_initializing || SubtaskDepthCombo.SelectedItem is not ComboBoxItem selected
            || !int.TryParse(selected.Tag?.ToString(), out var depth)
            || depth == _workspace.SubtaskDisplayDepth)
            return;

        var previousDepth = _workspace.SubtaskDisplayDepth;
        _workspace.SubtaskDisplayDepth = depth;
        if (!SaveWorkspace())
        {
            _workspace.SubtaskDisplayDepth = previousDepth;
            _initializing = true;
            SubtaskDepthCombo.SelectedItem = SubtaskDepthCombo.Items
                .OfType<ComboBoxItem>()
                .FirstOrDefault(item => item.Tag?.ToString() == previousDepth.ToString());
            _initializing = false;
            return;
        }

        RefreshViews();
    }

    private IReadOnlyList<WorkItem> GetFilteredItems(ViewTab tab)
    {
        var statusFilter = tab.UseGlobalFilters ? GetGlobalStatusFilter() : tab.StatusFilter;
        var typeFilter = tab.UseGlobalFilters ? GetGlobalTypeFilter() : tab.TypeFilter;
        var labelFilter = tab.UseGlobalFilters ? GetGlobalLabelFilter() : tab.LabelFilter;
        var dueFilter = tab.UseGlobalFilters ? GetGlobalDueFilter() : tab.DueFilter;
        var today = DateTime.Today;

        return _workspace.WorkItems.Where(item =>
                (statusFilter is null || item.Status.Equals(statusFilter, StringComparison.OrdinalIgnoreCase))
                && (typeFilter is null || item.Type.Equals(typeFilter, StringComparison.CurrentCultureIgnoreCase))
                && (labelFilter is null || item.Labels.Contains(labelFilter, StringComparer.CurrentCultureIgnoreCase))
                && dueFilter switch
                {
                    "오늘" => item.DueDate?.Date == today,
                    "임박" => item.DueDate?.Date >= today && item.DueDate?.Date <= today.AddDays(7),
                    "지연" => !item.IsCompleted && item.DueDate?.Date < today,
                    "없음" => item.DueDate is null,
                    _ => true
                })
            .OrderBy(item => item.DueDate ?? DateTime.MaxValue)
            .ThenBy(item => item.IsCompleted)
            .ThenBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private string? GetGlobalStatusFilter() => (StatusFilterCombo.SelectedItem as StatusFilterOption)?.Id;

    private string? GetGlobalTypeFilter() => (TypeFilterCombo.SelectedItem as FilterOption)?.Value;
    private string? GetGlobalLabelFilter() => (LabelFilterCombo.SelectedItem as FilterOption)?.Value;
    private string GetGlobalDueFilter() => (DueFilterCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "전체";

    private WorkItem? GetSelectedItem() => _activeEntry?.View.SelectedItem;

    private void UpdateSelectionButtons()
    {
        var hasSelection = !IsManagementActive() && GetSelectedItem() is not null;
        EditButton.IsEnabled = hasSelection;
        DeleteButton.IsEnabled = hasSelection;
    }

    private bool TryCommitWorkItem(WorkItem item, IReadOnlyCollection<WorkItem> subtaskChanges, bool isNew)
    {
        var candidate = _workspace.Copy();
        if (!isNew && candidate.WorkItems.All(existing => existing.Id != item.Id))
        {
            MessageBox.Show(this, LocalizationService.GetText("수정할 업무를 찾을 수 없습니다. 목록을 새로 고친 뒤 다시 시도해 주세요."),
                LocalizationService.GetText("업무 저장 오류"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        UpsertWorkItem(candidate.WorkItems, item);
        foreach (var changedSubtask in subtaskChanges)
            UpsertWorkItem(candidate.WorkItems, changedSubtask);

        AddTaxonomyFromItem(candidate, item);
        foreach (var changedSubtask in subtaskChanges)
            AddTaxonomyFromItem(candidate, changedSubtask);

        candidate.BindStatusDefinitions();
        try
        {
            _store.Save(candidate);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                LocalizationService.Format("Settings_SaveFailed",
                    LocalizationService.GetErrorText(ex.Message)),
                LocalizationService.GetText("저장 오류"), MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }

        _workspace.WorkItems = candidate.WorkItems;
        _workspace.WorkTypes = candidate.WorkTypes;
        _workspace.Labels = candidate.Labels;
        _workspace.Statuses = candidate.Statuses;
        _workspace.BindStatusDefinitions();
        RefreshFilterOptions();
        RefreshViews();
        return true;
    }

    private static void UpsertWorkItem(ObservableCollection<WorkItem> workItems, WorkItem item)
    {
        var index = workItems.ToList().FindIndex(existing => existing.Id == item.Id);
        var copy = item.Copy();
        if (index < 0)
            workItems.Add(copy);
        else
            workItems[index] = copy;
    }

    private static void AddTaxonomyFromItem(WorkspaceData workspace, WorkItem item)
    {
        if (workspace.WorkTypes.All(type => !type.Equals(item.Type, StringComparison.CurrentCultureIgnoreCase)))
            workspace.WorkTypes.Add(item.Type);

        foreach (var name in item.Labels.Where(label => !string.IsNullOrWhiteSpace(label)).Distinct(StringComparer.CurrentCultureIgnoreCase))
        {
            if (workspace.Labels.All(label => !label.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase)))
                workspace.Labels.Add(new TaskLabel { Name = name });
        }
    }

    private bool SaveWorkspace()
    {
        try
        {
            _store.Save(_workspace);
            return true;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                LocalizationService.Format("Settings_SaveFailed",
                    LocalizationService.GetErrorText(ex.Message)),
                LocalizationService.GetText("저장 오류"), MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

}
