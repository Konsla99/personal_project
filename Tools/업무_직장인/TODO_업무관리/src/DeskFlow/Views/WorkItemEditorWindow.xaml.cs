using System.Windows;
using System.Windows.Controls;
using System.Collections.ObjectModel;
using System.IO;
using Microsoft.Win32;
using DeskFlow.Controls;
using DeskFlow.Models;
using DeskFlow.Services;

namespace DeskFlow.Views;

public partial class WorkItemEditorWindow : Window
{
    private sealed record WorkTypeOption(string Value, string DisplayName);

    private readonly WorkspaceData _draftWorkspace;
    private readonly ObservableCollection<DeadlinePhase> _phases;
    private readonly ObservableCollection<TaskReference> _references;
    private readonly ObservableCollection<TaskLabel> _selectedLabels = [];
    private readonly IReadOnlyList<TaskStatusDefinition> _statuses;
    private readonly Dictionary<Guid, WorkItem> _subtaskChanges = [];
    private readonly Guid? _fixedParentId;
    public WorkItem Result { get; private set; }
    public IReadOnlyCollection<WorkItem> SubtaskChanges => _subtaskChanges.Values.Select(item => item.Copy()).ToList();

    public WorkItemEditorWindow(WorkspaceData workspace, WorkItem? item = null, Guid? fixedParentId = null,
        string? initialStatusId = null)
    {
        InitializeComponent();
        EditorScrollViewer.PreviewMouseWheel += (_, e) => MouseWheelSpeedRouter.ApplyMultiplierForOuterViewer(e, 2, EditorScrollViewer);
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(LocalizationService.Current.Culture.IetfLanguageTag);
        _draftWorkspace = workspace.Copy();
        _fixedParentId = fixedParentId;
        _statuses = _draftWorkspace.Statuses.ToList();
        Result = item?.Copy() ?? new WorkItem();
        if (item is null && initialStatusId is not null
            && _statuses.FirstOrDefault(status =>
                status.Id.Equals(initialStatusId, StringComparison.OrdinalIgnoreCase)) is TaskStatusDefinition initialStatus)
            Result.Status = initialStatus.Id;
        if (_fixedParentId is Guid parentId)
            Result.ParentId = parentId;
        Result.BindStatusDefinition(_statuses);
        HeaderText.Text = LocalizationService.GetText(item is null ? "새 업무" : "업무 수정");
        TypeBox.ItemsSource = _draftWorkspace.WorkTypes
            .Select(type => new WorkTypeOption(type, LocalizationService.GetWorkTypeDisplayName(type)))
            .ToList();
        TypeBox.DisplayMemberPath = nameof(WorkTypeOption.DisplayName);
        TypeBox.SelectedValuePath = nameof(WorkTypeOption.Value);
        _phases = new ObservableCollection<DeadlinePhase>(Result.DeadlinePhases.Select(phase => phase.Copy()));
        _references = new ObservableCollection<TaskReference>(Result.References.Select(reference => reference.Copy()));
        PhaseGrid.ItemsSource = _phases;
        ReferencesGrid.ItemsSource = _references;
        TitleBox.Text = Result.Title;
        DetailMarkdownEditor.SetMarkdown(Result.Detail);
        DetailMarkdownEditor.BeginEdit(focusEditor: false);
        TypeBox.SelectedValue = Result.Type;
        if (TypeBox.SelectedItem is null)
            TypeBox.Text = Result.Type;
        SelectedLabelsList.ItemsSource = _selectedLabels;
        LabelPicker.ItemsSource = _draftWorkspace.Labels
            .OrderBy(label => label.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        foreach (var name in Result.Labels
                     .Where(name => !string.IsNullOrWhiteSpace(name))
                     .Distinct(StringComparer.CurrentCultureIgnoreCase))
        {
            _selectedLabels.Add(_draftWorkspace.Labels.FirstOrDefault(label =>
                label.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase))
                ?? new TaskLabel { Name = name });
        }
        UpdateLabelAssignmentControls();
        StartDateInput.SelectedDate = Result.StartDate;
        DueDateInput.SelectedDate = Result.DueDate;
        StatusCombo.ItemsSource = _statuses;
        StatusCombo.SelectedValuePath = nameof(TaskStatusDefinition.Id);
        StatusCombo.SelectedValue = Result.Status;
        PhaseStartInput.SelectedDate = DateTime.Today;
        PhaseEndInput.SelectedDate = DateTime.Today;
        UpsertDraftWorkItem(Result);
        PopulateParents(_draftWorkspace.WorkItems, item?.Id, Result.ParentId);
        RefreshSubtasks();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var title = TitleBox.Text.Trim();
        if (title.Length == 0)
        {
            MessageBox.Show(this, LocalizationService.GetText("업무 제목을 입력해 주세요."), LocalizationService.GetText("제목 확인"), MessageBoxButton.OK, MessageBoxImage.Information);
            TitleBox.Focus();
            return;
        }

        if (!StartDateInput.TryCommitInput(out var startDate)
            || !DueDateInput.TryCommitInput(out var dueDate)
            || !PhaseStartInput.TryCommitInput(out _)
            || !PhaseEndInput.TryCommitInput(out _))
            return;

        if (dueDate is DateTime due && startDate is DateTime start && due < start)
        {
            MessageBox.Show(this, LocalizationService.GetText("완료 기한은 시작일보다 빠를 수 없습니다."), LocalizationService.GetText("날짜 확인"), MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!DetailMarkdownEditor.CommitPendingEdit())
            return;

        Result.Title = title;
        Result.Detail = DetailMarkdownEditor.Markdown.Trim();
        var typeText = TypeBox.Text.Trim();
        var selectedType = TypeBox.SelectedItem as WorkTypeOption;
        Result.Type = string.IsNullOrWhiteSpace(typeText)
            ? "업무"
            : selectedType is not null && typeText == selectedType.DisplayName
                ? selectedType.Value
                : typeText;
        Result.Labels = new ObservableCollection<string>(_selectedLabels
            .Select(label => label.Name.Trim())
            .Where(name => name.Length > 0)
            .Distinct(StringComparer.CurrentCultureIgnoreCase));
        Result.StartDate = startDate?.Date;
        Result.DueDate = dueDate?.Date;
        if (StatusCombo.SelectedItem is not TaskStatusDefinition newStatus)
        {
            MessageBox.Show(this, LocalizationService.GetText("업무 상태를 선택해 주세요."), LocalizationService.GetText("상태 확인"), MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var wasCompleted = Result.IsCompleted;
        if (newStatus.IsCompleted && !wasCompleted)
            Result.CompletedAt = DateTime.Now;
        else if (!newStatus.IsCompleted)
            Result.CompletedAt = null;
        Result.Status = newStatus.Id;
        Result.BindStatusDefinition(_statuses);
        Result.ParentId = _fixedParentId
            ?? (Guid.TryParse((ParentCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString(), out var parentId) ? parentId : null);
        Result.DeadlinePhases = new ObservableCollection<DeadlinePhase>(_phases.Select(phase => phase.Copy()));
        Result.References = new ObservableCollection<TaskReference>(_references.Select(reference => reference.Copy()));
        Result.ModifiedAt = DateTime.Now;
        UpsertDraftWorkItem(Result);
        DialogResult = true;
    }

    private void LabelPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => UpdateLabelAssignmentControls();

    private void AddLabelButton_Click(object sender, RoutedEventArgs e)
    {
        if (LabelPicker.SelectedItem is not TaskLabel selectedLabel
            || _selectedLabels.Any(label => label.Name.Equals(selectedLabel.Name, StringComparison.CurrentCultureIgnoreCase)))
            return;

        _selectedLabels.Add(selectedLabel);
        LabelPicker.SelectedItem = null;
        UpdateLabelAssignmentControls();
    }

    private void RemoveSelectedLabelButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: TaskLabel label })
            return;

        var selected = _selectedLabels.FirstOrDefault(item =>
            item.Name.Equals(label.Name, StringComparison.CurrentCultureIgnoreCase));
        if (selected is not null)
            _selectedLabels.Remove(selected);
        UpdateLabelAssignmentControls();
    }

    private void UpdateLabelAssignmentControls()
    {
        var hasCatalog = _draftWorkspace.Labels.Count > 0;
        var selectedLabel = LabelPicker.SelectedItem as TaskLabel;
        var alreadySelected = selectedLabel is not null && _selectedLabels.Any(label =>
            label.Name.Equals(selectedLabel.Name, StringComparison.CurrentCultureIgnoreCase));

        LabelPicker.IsEnabled = hasCatalog;
        AddLabelButton.IsEnabled = hasCatalog && selectedLabel is not null && !alreadySelected;
        LabelCatalogEmptyText.Visibility = hasCatalog ? Visibility.Collapsed : Visibility.Visible;
    }

    private void PopulateParents(IEnumerable<WorkItem> items, Guid? currentId, Guid? selectedParentId)
    {
        ParentCombo.Items.Clear();

        if (_fixedParentId is Guid fixedParentId)
        {
            var parent = items.FirstOrDefault(candidate => candidate.Id == fixedParentId);
            ParentCombo.Items.Add(new ComboBoxItem
            {
                Content = parent?.Title ?? LocalizationService.GetText("상위 업무"),
                Tag = fixedParentId.ToString()
            });
            ParentCombo.SelectedIndex = 0;
            ParentCombo.IsEnabled = false;
            return;
        }

        ParentCombo.IsEnabled = true;
        ParentCombo.Items.Add(new ComboBoxItem { Content = LocalizationService.GetText("상위 업무 없음"), Tag = string.Empty });
        var excluded = new HashSet<Guid>();
        if (currentId is Guid rootId)
        {
            excluded.Add(rootId);
            var changed = true;
            while (changed)
            {
                changed = false;
                foreach (var child in items.Where(candidate => candidate.ParentId is Guid parent && excluded.Contains(parent)))
                    changed |= excluded.Add(child.Id);
            }
        }

        foreach (var candidate in items.Where(candidate => !excluded.Contains(candidate.Id)).OrderBy(candidate => candidate.Title))
            ParentCombo.Items.Add(new ComboBoxItem { Content = candidate.Title, Tag = candidate.Id.ToString() });

        ParentCombo.SelectedIndex = 0;
        if (selectedParentId is Guid parentId)
            ParentCombo.SelectedItem = ParentCombo.Items.OfType<ComboBoxItem>().FirstOrDefault(option => option.Tag?.ToString() == parentId.ToString())
                                       ?? ParentCombo.Items[0];
    }

    private void AddSubtaskButton_Click(object sender, RoutedEventArgs e) => OpenSubtaskEditor(null);

    private void EditSubtaskButton_Click(object sender, RoutedEventArgs e)
    {
        if (SubtasksGrid.SelectedItem is WorkItem selected)
            OpenSubtaskEditor(selected);
    }

    private void OpenSubtaskEditor(WorkItem? existingItem)
    {
        var editor = existingItem is null
            ? new WorkItemEditorWindow(_draftWorkspace, fixedParentId: Result.Id)
            : new WorkItemEditorWindow(_draftWorkspace, existingItem);
        editor.Owner = this;
        if (editor.ShowDialog() != true)
            return;

        StageSubtaskChange(editor.Result);
        foreach (var changedDescendant in editor.SubtaskChanges)
            StageSubtaskChange(changedDescendant);

        _draftWorkspace.BindStatusDefinitions();
        RefreshSubtasks();
    }

    private void StageSubtaskChange(WorkItem item)
    {
        var copy = item.Copy();
        UpsertDraftWorkItem(copy);
        _subtaskChanges[copy.Id] = copy;
    }

    private void UpsertDraftWorkItem(WorkItem item)
    {
        var index = _draftWorkspace.WorkItems.ToList().FindIndex(candidate => candidate.Id == item.Id);
        var copy = item.Copy();
        if (index < 0)
            _draftWorkspace.WorkItems.Add(copy);
        else
            _draftWorkspace.WorkItems[index] = copy;
    }

    private void RefreshSubtasks()
    {
        var children = _draftWorkspace.WorkItems
            .Where(item => item.ParentId == Result.Id)
            .OrderBy(item => item.DueDate ?? DateTime.MaxValue)
            .ThenBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        SubtasksGrid.ItemsSource = children;
        SubtasksEmptyHint.Visibility = children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EditSubtaskButton.IsEnabled = false;
    }

    private void SubtasksGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        EditSubtaskButton.IsEnabled = SubtasksGrid.SelectedItem is WorkItem;

    private void PhaseGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PhaseGrid.SelectedItem is not DeadlinePhase phase)
            return;
        PhaseNameBox.Text = phase.Name;
        PhaseStartInput.SelectedDate = phase.StartDate;
        PhaseEndInput.SelectedDate = phase.EndDate;
        PhaseColorPicker.SelectedColor = phase.Color;
    }

    private void SavePhaseButton_Click(object sender, RoutedEventArgs e)
    {
        var name = PhaseNameBox.Text.Trim();
        if (name.Length == 0)
        {
            MessageBox.Show(this, LocalizationService.GetText("단계 이름을 입력해 주세요."), LocalizationService.GetText("기한 단계 확인"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!PhaseStartInput.TryCommitInput(out var startDate)
            || !PhaseEndInput.TryCommitInput(out var endDate)
            || startDate is not DateTime start
            || endDate is not DateTime end
            || end.Date < start.Date)
        {
            MessageBox.Show(this, LocalizationService.GetText("유효한 시작일·종료일을 입력해 주세요. 종료일은 시작일보다 빠를 수 없습니다."), LocalizationService.GetText("기한 단계 확인"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var color = PhaseColorPicker.SelectedColor;

        if (PhaseGrid.SelectedItem is DeadlinePhase selected)
        {
            selected.Name = name;
            selected.StartDate = start.Date;
            selected.EndDate = end.Date;
            selected.Color = color;
            PhaseGrid.Items.Refresh();
        }
        else
        {
            _phases.Add(new DeadlinePhase { Name = name, StartDate = start.Date, EndDate = end.Date, Color = color });
        }
        PhaseGrid.SelectedItem = null;
        PhaseNameBox.Clear();
    }

    private void DeletePhaseButton_Click(object sender, RoutedEventArgs e)
    {
        if (PhaseGrid.SelectedItem is DeadlinePhase selected)
            _phases.Remove(selected);
    }

    private void AddFilesButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = LocalizationService.GetText("업무 파일 선택"), Multiselect = true, CheckFileExists = true };
        if (dialog.ShowDialog(this) != true)
            return;

        foreach (var path in dialog.FileNames)
        {
            if (_references.Any(reference => reference.Kind == TaskReferenceKind.File
                                            && reference.Location.Equals(path, StringComparison.OrdinalIgnoreCase)))
                continue;
            _references.Add(new TaskReference
            {
                Kind = TaskReferenceKind.File,
                Description = Path.GetFileName(path),
                Location = path
            });
        }
    }

    private void AddFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = LocalizationService.GetText("업무 폴더 선택"), Multiselect = false };
        if (dialog.ShowDialog(this) != true)
            return;

        var path = dialog.FolderName;
        if (_references.Any(reference => reference.Kind == TaskReferenceKind.Folder
                                        && reference.Location.Equals(path, StringComparison.OrdinalIgnoreCase)))
            return;
        _references.Add(new TaskReference
        {
            Kind = TaskReferenceKind.Folder,
            Description = new DirectoryInfo(path).Name,
            Location = path
        });
    }

    private void SaveWebReferenceButton_Click(object sender, RoutedEventArgs e)
    {
        var location = ReferenceLocationBox.Text.Trim();
        if (!Uri.TryCreate(location, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https"))
        {
            MessageBox.Show(this, LocalizationService.GetText("http 또는 https로 시작하는 웹 주소를 입력해 주세요."), LocalizationService.GetText("웹 링크 확인"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            ReferenceLocationBox.Focus();
            return;
        }

        var description = ReferenceDescriptionBox.Text.Trim();
        if (ReferencesGrid.SelectedItem is TaskReference { Kind: TaskReferenceKind.Web } selected)
        {
            selected.Location = uri.AbsoluteUri;
            selected.Description = description.Length == 0 ? uri.Host : description;
        }
        else
        {
            _references.Add(new TaskReference
            {
                Kind = TaskReferenceKind.Web,
                Description = description.Length == 0 ? uri.Host : description,
                Location = uri.AbsoluteUri
            });
        }
        ReferencesGrid.Items.Refresh();
        ReferenceDescriptionBox.Clear();
        ReferenceLocationBox.Clear();
    }

    private void SaveReferenceAliasButton_Click(object sender, RoutedEventArgs e)
    {
        if (ReferencesGrid.SelectedItem is not TaskReference selected)
        {
            MessageBox.Show(this, LocalizationService.GetText("별칭을 저장할 연결 항목을 먼저 선택해 주세요."), LocalizationService.GetText("별칭 저장"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var alias = ReferenceDescriptionBox.Text.Trim();
        if (alias.Length == 0)
        {
            MessageBox.Show(this, LocalizationService.GetText("별칭을 입력해 주세요."), LocalizationService.GetText("별칭 저장"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            ReferenceDescriptionBox.Focus();
            return;
        }

        selected.Description = alias;
        ReferencesGrid.Items.Refresh();
    }

    private void OpenReferenceButton_Click(object sender, RoutedEventArgs e)
    {
        if (ReferencesGrid.SelectedItem is not TaskReference selected)
            return;
        try
        {
            ReferenceLauncher.Open(selected);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
        {
            MessageBox.Show(this, LocalizationService.GetErrorText(ex.Message), LocalizationService.GetText("참조 항목을 열 수 없습니다"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RelinkReferenceButton_Click(object sender, RoutedEventArgs e)
    {
        if (ReferencesGrid.SelectedItem is not TaskReference selected)
            return;

        switch (selected.Kind)
        {
            case TaskReferenceKind.File:
            {
                var dialog = new OpenFileDialog { Title = LocalizationService.GetText("연결할 파일 선택"), CheckFileExists = true, FileName = Path.GetFileName(selected.Location) };
                if (dialog.ShowDialog(this) == true)
                    selected.Location = dialog.FileName;
                break;
            }
            case TaskReferenceKind.Folder:
            {
                var dialog = new OpenFolderDialog { Title = LocalizationService.GetText("연결할 폴더 선택"), Multiselect = false };
                if (dialog.ShowDialog(this) == true)
                    selected.Location = dialog.FolderName;
                break;
            }
            case TaskReferenceKind.Web:
                if (Uri.TryCreate(ReferenceLocationBox.Text.Trim(), UriKind.Absolute, out var uri)
                    && uri.Scheme is "http" or "https")
                    selected.Location = uri.AbsoluteUri;
                else
                {
                    MessageBox.Show(this, LocalizationService.GetText("http 또는 https 주소를 입력해 주세요."), LocalizationService.GetText("웹 링크 확인"), MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                break;
        }
        ReferencesGrid.Items.Refresh();
    }

    private void DeleteReferenceButton_Click(object sender, RoutedEventArgs e)
    {
        if (ReferencesGrid.SelectedItem is TaskReference selected)
            _references.Remove(selected);
    }

    private void ReferencesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ReferencesGrid.SelectedItem is TaskReference reference)
        {
            ReferenceDescriptionBox.Text = reference.Description;
            ReferenceLocationBox.Text = reference.Location;
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
