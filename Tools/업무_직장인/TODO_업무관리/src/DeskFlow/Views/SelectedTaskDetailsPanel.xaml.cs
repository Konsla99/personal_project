using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using DeskFlow.Controls;
using DeskFlow.Models;
using DeskFlow.Services;
using Microsoft.Win32;

namespace DeskFlow.Views;

public sealed record WorkItemSubtaskRow(WorkItem Item, int Depth)
{
    public Thickness Indent => new(Depth * 12, 0, 0, 6);
}

public sealed record WorkTypeOption(string Value, string DisplayName);

public sealed class DeadlinePhaseEditRow : INotifyPropertyChanged
{
    private string _name;
    private DateTime? _startDate;
    private DateTime? _endDate;
    private string _color;

    public Guid Id { get; }
    public string Name { get => _name; set => SetField(ref _name, value); }
    public DateTime? StartDate { get => _startDate; set => SetField(ref _startDate, value); }
    public DateTime? EndDate { get => _endDate; set => SetField(ref _endDate, value); }
    public string Color { get => _color; set => SetField(ref _color, value); }

    public DeadlinePhaseEditRow(DeadlinePhase phase)
    {
        Id = phase.Id;
        _name = phase.Name;
        _startDate = phase.StartDate;
        _endDate = phase.EndDate;
        _color = phase.Color;
    }

    public DeadlinePhaseEditRow()
    {
        Id = Guid.NewGuid();
        _name = string.Empty;
        _startDate = DateTime.Today;
        _endDate = DateTime.Today;
        _color = "#35A66F";
    }

    public DeadlinePhase ToModel() => new()
    {
        Id = Id,
        Name = Name.Trim(),
        StartDate = StartDate!.Value.Date,
        EndDate = EndDate!.Value.Date,
        Color = Color
    };

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public sealed class ReferenceEditRow : INotifyPropertyChanged
{
    private string _description;
    private string _location;

    public Guid Id { get; }
    public TaskReferenceKind Kind { get; }
    public string Description { get => _description; set => SetField(ref _description, value); }
    public string Location { get => _location; set => SetField(ref _location, value); }
    public string KindLabel => Kind switch
    {
        TaskReferenceKind.File => LocalizationService.Get("ReferenceKind_File"),
        TaskReferenceKind.Folder => LocalizationService.Get("ReferenceKind_Folder"),
        _ => LocalizationService.Get("ReferenceKind_Web")
    };
    public bool CanBrowse => Kind is TaskReferenceKind.File or TaskReferenceKind.Folder;

    public ReferenceEditRow(TaskReference reference)
    {
        Id = reference.Id;
        Kind = reference.Kind;
        _description = reference.Description;
        _location = reference.Location;
    }

    public TaskReference ToModel() => new()
    {
        Id = Id,
        Kind = Kind,
        Description = Description.Trim(),
        Location = Location.Trim()
    };

    public event PropertyChangedEventHandler? PropertyChanged;

    public void RefreshLocalizedText() => PropertyChanged?.Invoke(this,
        new PropertyChangedEventArgs(nameof(KindLabel)));

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public partial class SelectedTaskDetailsPanel : UserControl
{
    private WorkItem? _task;
    private IReadOnlyList<TaskStatusDefinition> _statuses = [];
    private IReadOnlyList<string> _workTypes = [];
    private IReadOnlyCollection<TaskLabel> _labelCatalog = [];
    private string? _editingSection;
    private string? _editingInlineField;
    private ObservableCollection<DeadlinePhaseEditRow> _phaseDrafts = [];
    private ObservableCollection<ReferenceEditRow> _referenceDrafts = [];

    public Func<WorkItem, bool>? SaveRequested { get; set; }
    public Action<WorkItem>? SubtaskEditRequested { get; set; }
    public event EventHandler? CollapseRequested;
    public Guid? SelectedTaskId => _task?.Id;

    public SelectedTaskDetailsPanel()
    {
        InitializeComponent();
        TaskDetailMarkdownEditor.EmptyMessage = LocalizationService.GetText("상세 메모가 없습니다.");
        TaskDetailMarkdownEditor.SaveMarkdownRequested = SaveTaskDetail;
        TaskDetailMarkdownEditor.BeginEditRequested = CanBeginMarkdownEditing;
        TaskDetailMarkdownEditor.EditingStateChanged += MarkdownEditor_EditingStateChanged;
        TaskDetailMarkdownEditor.MarkdownLinkRequested += MarkdownLink_RequestNavigate;
    }

    public void RefreshLocalizedText()
    {
        if (_task is not null)
        {
            TaskStatusText.Text = _task.StatusLabel;
            TaskTypeText.Text = _task.TypeDisplay;
        }

        TaskDetailMarkdownEditor.EmptyMessage = LocalizationService.GetText("상세 메모가 없습니다.");

        MetadataStatusCombo.Items.Refresh();
        LabelPicker.Items.Refresh();
        if (_editingInlineField == "type")
        {
            var selectedType = MetadataTypeCombo.SelectedItem as WorkTypeOption;
            var currentText = MetadataTypeCombo.Text;
            MetadataTypeCombo.ItemsSource = _workTypes.Select(type => new WorkTypeOption(
                type, LocalizationService.GetWorkTypeDisplayName(type))).ToList();
            MetadataTypeCombo.DisplayMemberPath = nameof(WorkTypeOption.DisplayName);
            MetadataTypeCombo.SelectedValuePath = nameof(WorkTypeOption.Value);
            if (selectedType is null)
                MetadataTypeCombo.Text = currentText;
            else
                MetadataTypeCombo.SelectedValue = selectedType.Value;
        }
        else
        {
            MetadataTypeCombo.Items.Refresh();
        }
        References.Items.Refresh();
        ReferenceEditorList.Items.Refresh();
        foreach (var reference in _referenceDrafts)
            reference.RefreshLocalizedText();
        foreach (var dateEntry in FindVisualChildren<DateEntryControl>(this))
            dateEntry.RefreshLocalizedText();
    }

    private void CollapseButton_Click(object sender, RoutedEventArgs e)
        => CollapseRequested?.Invoke(this, EventArgs.Empty);

    public bool SetTask(
        WorkItem? item,
        IReadOnlyCollection<WorkItem> allItems,
        IReadOnlyList<TaskStatusDefinition> statuses,
        IReadOnlyList<string> workTypes,
        IReadOnlyCollection<TaskLabel> labels)
    {
        var taskChanged = _task?.Id != item?.Id;
        if (taskChanged && !CommitPendingInlineField())
            return false;

        if (taskChanged)
        {
            _editingSection = null;
            _editingInlineField = null;
            NewLabelBox.Clear();
        }

        _task = item;
        _statuses = statuses;
        _workTypes = workTypes;
        _labelCatalog = labels;
        LabelPicker.ItemsSource = _labelCatalog
            .OrderBy(label => label.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        NoSelectionText.Visibility = item is null ? Visibility.Visible : Visibility.Collapsed;
        TaskDetailsContent.Visibility = item is null ? Visibility.Collapsed : Visibility.Visible;
        if (item is null)
        {
            UpdateLabelAssignmentControls();
            TaskDetailMarkdownEditor.SetMarkdown(null);
            return true;
        }

        if (taskChanged || !TaskDetailMarkdownEditor.IsEditing
            && TaskDetailMarkdownEditor.Markdown != (item.Detail ?? string.Empty))
        {
            TaskDetailMarkdownEditor.SetMarkdown(item.Detail);
        }

        TaskTitleText.Text = item.Title;
        TaskStatusText.Text = item.StatusLabel;
        TaskStatusText.Foreground = item.StatusColorBrush;
        TaskTypeText.Text = item.TypeDisplay;
        var culture = LocalizationService.Current.Culture;
        TaskStartDateText.Text = item.StartDate?.ToString("d", culture) ?? LocalizationService.GetText("시작일 없음");
        TaskDueDateText.Text = item.DueDate?.ToString("d", culture) ?? LocalizationService.GetText("기한 없음");
        var parentPath = WorkItemHierarchyService.GetParentPath(item.Id, allItems);
        ParentPathText.Text = string.IsNullOrWhiteSpace(parentPath)
            ? string.Empty
            : LocalizationService.Format("Context_ParentTaskPath", parentPath);
        ParentPathText.Visibility = string.IsNullOrWhiteSpace(parentPath) ? Visibility.Collapsed : Visibility.Visible;

        var labelDisplays = item.Labels
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.CurrentCultureIgnoreCase)
            .Select(name => _labelCatalog.FirstOrDefault(label =>
                label.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase))
                ?? new TaskLabel { Name = name })
            .ToList();
        TaskLabels.ItemsSource = labelDisplays;
        NoLabelsText.Visibility = labelDisplays.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var phases = item.DeadlinePhases.OrderBy(phase => phase.StartDate).ToList();
        DeadlinePhases.ItemsSource = phases;
        NoPhasesText.Visibility = phases.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var subtasks = FlattenSubtasks(item);
        Subtasks.ItemsSource = subtasks;
        SubtaskCountText.Text = LocalizationService.Format("Context_ItemCount", subtasks.Count);
        NoSubtasksText.Visibility = subtasks.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var references = item.References.ToList();
        References.ItemsSource = references;
        ReferenceCountText.Text = LocalizationService.Format("Context_ItemCount", references.Count);
        NoReferencesText.Visibility = references.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        ApplyEditingState();
        ApplyInlineEditingState();
        UpdateLabelAssignmentControls();
        return true;
    }

    public bool CommitPendingChanges() => CommitPendingInlineField();

    private void TaskTitleText_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_task is null || _editingSection is not null || !CommitPendingInlineField())
            return;

        _editingInlineField = "title";
        MetadataTitleBox.Text = _task.Title;
        ApplyInlineEditingState();
        MetadataTitleBox.Focus();
        MetadataTitleBox.SelectAll();
        e.Handled = true;
    }

    private void TaskStartDateText_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_task is null || _editingSection is not null || !CommitPendingInlineField())
            return;

        _editingInlineField = "startDate";
        StartDateInlineInput.SelectedDate = _task.StartDate;
        ApplyInlineEditingState();
        StartDateInlineInput.FocusInput();
        e.Handled = true;
    }

    private void TaskDueDateText_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_task is null || _editingSection is not null || !CommitPendingInlineField())
            return;

        _editingInlineField = "dueDate";
        DueDateInlineInput.SelectedDate = _task.DueDate;
        ApplyInlineEditingState();
        DueDateInlineInput.FocusInput();
        e.Handled = true;
    }

    private void MarkdownLink_RequestNavigate(object? sender, RequestNavigateEventArgs e)
    {
        if (e.Uri is not { IsAbsoluteUri: true } uri || uri.Scheme is not ("http" or "https"))
            return;

        try
        {
            ReferenceLauncher.Open(new TaskReference
            {
                Kind = TaskReferenceKind.Web,
                Description = uri.AbsoluteUri,
                Location = uri.AbsoluteUri
            });
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException
                                   or UnauthorizedAccessException or System.ComponentModel.Win32Exception
                                   or System.Security.SecurityException)
        {
            ShowInputError(LocalizationService.GetErrorText(ex.Message), LocalizationService.GetText("연결 항목을 열 수 없습니다"));
        }
        e.Handled = true;
    }

    private bool CanBeginMarkdownEditing()
    {
        if (_task is null || _editingSection is not null)
            return false;

        return _editingInlineField == "detail" || CommitPendingInlineField();
    }

    private bool SaveTaskDetail(string markdown)
    {
        if (_task is null)
            return false;

        if (markdown == (_task.Detail ?? string.Empty))
        {
            if (_editingInlineField == "detail")
                _editingInlineField = null;
            ApplyInlineEditingState();
            return true;
        }

        var updated = _task.Copy();
        updated.Detail = markdown;
        updated.ModifiedAt = DateTime.Now;
        if (_editingInlineField == "detail")
            _editingInlineField = null;
        ApplyInlineEditingState();

        if (SaveRequested?.Invoke(updated) == true)
            return true;

        if (_task is not null)
            _editingInlineField = "detail";
        ApplyInlineEditingState();
        return false;
    }

    private void MarkdownEditor_EditingStateChanged(object? sender, EventArgs e)
    {
        if (TaskDetailMarkdownEditor.IsEditing && _task is not null && _editingSection is null)
            _editingInlineField = "detail";
        else if (_editingInlineField == "detail")
            _editingInlineField = null;

        ApplyInlineEditingState();
    }

    private void TaskStatusText_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_task is null || _editingSection is not null || !CommitPendingInlineField())
            return;

        _editingInlineField = "status";
        MetadataStatusCombo.ItemsSource = _statuses;
        MetadataStatusCombo.SelectedValue = _task.Status;
        ApplyInlineEditingState();
        MetadataStatusCombo.Focus();
        MetadataStatusCombo.IsDropDownOpen = true;
        e.Handled = true;
    }

    private void TaskTypeText_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (_task is null || _editingSection is not null || !CommitPendingInlineField())
            return;

        _editingInlineField = "type";
        MetadataTypeCombo.ItemsSource = _workTypes.Select(type => new WorkTypeOption(
            type, LocalizationService.GetWorkTypeDisplayName(type))).ToList();
        MetadataTypeCombo.DisplayMemberPath = nameof(WorkTypeOption.DisplayName);
        MetadataTypeCombo.SelectedValuePath = nameof(WorkTypeOption.Value);
        MetadataTypeCombo.SelectedValue = _task.Type;
        if (MetadataTypeCombo.SelectedItem is null)
            MetadataTypeCombo.Text = _task.Type;
        ApplyInlineEditingState();
        MetadataTypeCombo.Focus();
        MetadataTypeCombo.IsDropDownOpen = true;
        if (MetadataTypeCombo.Template.FindName("PART_EditableTextBox", MetadataTypeCombo) is TextBox input)
        {
            input.Focus();
            input.SelectAll();
        }
        e.Handled = true;
    }

    private void InlineField_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter && _editingInlineField == "title")
        {
            CommitInlineField("title", MetadataTitleBox.Text);
            e.Handled = true;
        }
        else if (e.Key == System.Windows.Input.Key.Escape)
        {
            CancelInlineField();
            e.Handled = true;
        }
    }

    private void InlineCombo_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter && _editingInlineField == "type")
        {
            CommitInlineField("type", MetadataTypeCombo.Text);
            e.Handled = true;
        }
        else if (e.Key == System.Windows.Input.Key.Escape)
        {
            CancelInlineField();
            e.Handled = true;
        }
    }

    private void InlineCombo_DropDownClosed(object sender, EventArgs e)
    {
        if (_editingInlineField == "status" && MetadataStatusCombo.SelectedItem is TaskStatusDefinition status)
            CommitInlineField("status", status.Id);
        else if (_editingInlineField == "type")
            CommitInlineField("type", MetadataTypeCombo.Text);
    }

    private void InlineField_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_editingInlineField == "title")
            CommitInlineField("title", MetadataTitleBox.Text);
        else if (_editingInlineField == "type")
            CommitInlineField("type", MetadataTypeCombo.Text);
    }

    private void InlineDate_CommitRequested(object? sender, EventArgs e)
    {
        if (ReferenceEquals(sender, StartDateInlineInput) && _editingInlineField == "startDate")
            CommitInlineDate("startDate", StartDateInlineInput);
        else if (ReferenceEquals(sender, DueDateInlineInput) && _editingInlineField == "dueDate")
            CommitInlineDate("dueDate", DueDateInlineInput);
    }

    private void CommitInlineDate(string field, DateEntryControl input)
    {
        if (_task is null || _editingInlineField != field || !input.TryCommitInput(out var selectedDate))
            return;

        var otherDate = field == "startDate" ? _task.DueDate : _task.StartDate;
        if (selectedDate is DateTime date && otherDate is DateTime other
            && (field == "startDate" ? other.Date < date.Date : date.Date < other.Date))
        {
            ShowInputError(LocalizationService.GetText("완료 기한은 시작일보다 빠를 수 없습니다."), LocalizationService.GetText("날짜 확인"));
            input.FocusInput();
            return;
        }

        var previousDate = field == "startDate" ? _task.StartDate : _task.DueDate;
        if (selectedDate?.Date == previousDate?.Date)
        {
            CancelInlineField();
            return;
        }

        var updated = _task.Copy();
        if (field == "startDate")
            updated.StartDate = selectedDate?.Date;
        else
            updated.DueDate = selectedDate?.Date;
        updated.ModifiedAt = DateTime.Now;
        _editingInlineField = null;
        ApplyInlineEditingState();
        if (SaveRequested?.Invoke(updated) == true)
            return;

        _editingInlineField = field;
        ApplyInlineEditingState();
    }

    private void CommitInlineField(string field, string value)
    {
        if (_task is null || _editingInlineField != field)
            return;

        var updated = _task.Copy();
        switch (field)
        {
            case "title":
                value = value.Trim();
                if (value.Length == 0)
                {
                    ShowInputError(LocalizationService.GetText("업무 제목을 입력해 주세요."), LocalizationService.GetText("제목 확인"));
                    MetadataTitleBox.Focus();
                    return;
                }
                if (value == _task.Title)
                {
                    CancelInlineField();
                    return;
                }
                updated.Title = value;
                break;
            case "status":
                var status = _statuses.FirstOrDefault(candidate =>
                    candidate.Id.Equals(value, StringComparison.OrdinalIgnoreCase));
                if (status is null)
                {
                    CancelInlineField();
                    return;
                }
                if (status.Id.Equals(_task.Status, StringComparison.OrdinalIgnoreCase))
                {
                    CancelInlineField();
                    return;
                }
                if (status.IsCompleted && !_task.IsCompleted)
                    updated.CompletedAt = DateTime.Now;
                else if (!status.IsCompleted)
                    updated.CompletedAt = null;
                updated.Status = status.Id;
                updated.BindStatusDefinition(_statuses);
                break;
            case "type":
                var selectedType = MetadataTypeCombo.SelectedItem as WorkTypeOption;
                value = selectedType is not null && value == selectedType.DisplayName
                    ? selectedType.Value
                    : string.IsNullOrWhiteSpace(value) ? "업무" : value.Trim();
                if (value.Equals(_task.Type, StringComparison.CurrentCultureIgnoreCase))
                {
                    CancelInlineField();
                    return;
                }
                updated.Type = value;
                break;
            default:
                return;
        }

        updated.ModifiedAt = DateTime.Now;
        _editingInlineField = null;
        ApplyInlineEditingState();
        if (SaveRequested?.Invoke(updated) == true)
            return;

        _editingInlineField = field;
        ApplyInlineEditingState();
    }

    private bool CommitPendingInlineField()
    {
        switch (_editingInlineField)
        {
            case "title":
                CommitInlineField("title", MetadataTitleBox.Text);
                break;
            case "status" when MetadataStatusCombo.SelectedItem is TaskStatusDefinition status:
                CommitInlineField("status", status.Id);
                break;
            case "type":
                CommitInlineField("type", MetadataTypeCombo.Text);
                break;
            case "detail":
                TaskDetailMarkdownEditor.CommitPendingEdit();
                break;
            case "startDate":
                CommitInlineDate("startDate", StartDateInlineInput);
                break;
            case "dueDate":
                CommitInlineDate("dueDate", DueDateInlineInput);
                break;
        }

        return _editingInlineField is null;
    }

    private void CancelInlineField()
    {
        var field = _editingInlineField;
        if (field is null)
            return;

        _editingInlineField = null;
        if (field == "title" && _task is not null)
            MetadataTitleBox.Text = _task.Title;
        else if (field == "status" && _task is not null)
            MetadataStatusCombo.SelectedValue = _task.Status;
        else if (field == "type" && _task is not null)
        {
            MetadataTypeCombo.SelectedValue = _task.Type;
            if (MetadataTypeCombo.SelectedItem is null)
                MetadataTypeCombo.Text = _task.Type;
        }
        else if (field == "detail")
            TaskDetailMarkdownEditor.CancelEdit();
        else if (field == "startDate" && _task is not null)
            StartDateInlineInput.SelectedDate = _task.StartDate;
        else if (field == "dueDate" && _task is not null)
            DueDateInlineInput.SelectedDate = _task.DueDate;
        ApplyInlineEditingState();
        MetadataStatusCombo.IsDropDownOpen = false;
        MetadataTypeCombo.IsDropDownOpen = false;
    }

    private void ApplyInlineEditingState()
    {
        TaskTitleText.Visibility = _editingInlineField == "title" ? Visibility.Collapsed : Visibility.Visible;
        MetadataTitleBox.Visibility = _editingInlineField == "title" ? Visibility.Visible : Visibility.Collapsed;
        TaskStatusText.Visibility = _editingInlineField == "status" ? Visibility.Collapsed : Visibility.Visible;
        MetadataStatusCombo.Visibility = _editingInlineField == "status" ? Visibility.Visible : Visibility.Collapsed;
        TaskTypeText.Visibility = _editingInlineField == "type" ? Visibility.Collapsed : Visibility.Visible;
        MetadataTypeCombo.Visibility = _editingInlineField == "type" ? Visibility.Visible : Visibility.Collapsed;
        TaskStartDateText.Visibility = _editingInlineField == "startDate" ? Visibility.Collapsed : Visibility.Visible;
        StartDateInlineInput.Visibility = _editingInlineField == "startDate" ? Visibility.Visible : Visibility.Collapsed;
        TaskDueDateText.Visibility = _editingInlineField == "dueDate" ? Visibility.Collapsed : Visibility.Visible;
        DueDateInlineInput.Visibility = _editingInlineField == "dueDate" ? Visibility.Visible : Visibility.Collapsed;
        TaskDetailMarkdownEditor.IsHitTestVisible = _task is not null && _editingSection is null;
        TaskStartDateText.IsHitTestVisible = _editingSection is null;
        TaskDueDateText.IsHitTestVisible = _editingSection is null;
    }

    private void LabelPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
        => UpdateLabelAssignmentControls();

    private void NewLabelBox_TextChanged(object sender, TextChangedEventArgs e)
        => UpdateLabelAssignmentControls();

    private void NewLabelBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter)
            return;

        CreateAndAddLabelButton_Click(sender, e);
        e.Handled = true;
    }

    private void CreateAndAddLabelButton_Click(object sender, RoutedEventArgs e)
    {
        if (_task is null)
            return;

        var requestedName = NewLabelBox.Text.Trim();
        if (requestedName.Length == 0)
            return;

        var existingLabel = _labelCatalog.FirstOrDefault(label =>
            label.Name.Equals(requestedName, StringComparison.CurrentCultureIgnoreCase));
        var labelName = existingLabel?.Name ?? requestedName;
        if (_task.Labels.Contains(labelName, StringComparer.CurrentCultureIgnoreCase))
            return;

        if (SaveLabelAssignments(_task.Labels.Append(labelName)))
            NewLabelBox.Clear();
    }

    private void AddLabelButton_Click(object sender, RoutedEventArgs e)
    {
        if (_task is null || LabelPicker.SelectedItem is not TaskLabel selectedLabel
            || _task.Labels.Contains(selectedLabel.Name, StringComparer.CurrentCultureIgnoreCase))
            return;

        var labels = _task.Labels.Append(selectedLabel.Name);
        if (SaveLabelAssignments(labels))
            LabelPicker.SelectedItem = null;
    }

    private void RemoveTaskLabelButton_Click(object sender, RoutedEventArgs e)
    {
        if (_task is null || sender is not Button { Tag: TaskLabel selectedLabel })
            return;

        var labels = _task.Labels.Where(name =>
            !name.Equals(selectedLabel.Name, StringComparison.CurrentCultureIgnoreCase));
        SaveLabelAssignments(labels);
    }

    private bool SaveLabelAssignments(IEnumerable<string> labels)
    {
        if (_task is null)
            return false;

        var updated = _task.Copy();
        updated.Labels = new ObservableCollection<string>(labels
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.CurrentCultureIgnoreCase));
        updated.ModifiedAt = DateTime.Now;
        return SaveRequested?.Invoke(updated) == true;
    }

    private void UpdateLabelAssignmentControls()
    {
        var hasCatalog = _labelCatalog.Count > 0;
        var selectedLabel = LabelPicker.SelectedItem as TaskLabel;
        var alreadyAssigned = selectedLabel is not null && _task?.Labels.Contains(
            selectedLabel.Name, StringComparer.CurrentCultureIgnoreCase) == true;
        var requestedName = NewLabelBox.Text.Trim();
        var newLabelAlreadyAssigned = requestedName.Length > 0 && _task?.Labels.Contains(
            requestedName, StringComparer.CurrentCultureIgnoreCase) == true;

        LabelPicker.IsEnabled = hasCatalog && _editingSection is null;
        AddLabelButton.IsEnabled = hasCatalog && selectedLabel is not null && !alreadyAssigned
                                   && _editingSection is null;
        NewLabelBox.IsEnabled = _task is not null && _editingSection is null;
        CreateAndAddLabelButton.IsEnabled = _task is not null && requestedName.Length > 0
                                            && !newLabelAlreadyAssigned && _editingSection is null;
        LabelCatalogEmptyText.Visibility = hasCatalog ? Visibility.Collapsed : Visibility.Visible;
    }

    private void EditSectionButton_Click(object sender, RoutedEventArgs e)
    {
        if (_task is null || sender is not Button { Tag: string section })
            return;
        if (_editingSection is not null || !CommitPendingInlineField())
            return;

        _editingSection = section;
        switch (section)
        {
            case "phases":
                _phaseDrafts = new ObservableCollection<DeadlinePhaseEditRow>(
                    _task.DeadlinePhases.OrderBy(phase => phase.StartDate).Select(phase => new DeadlinePhaseEditRow(phase)));
                PhaseEditorList.ItemsSource = _phaseDrafts;
                break;
            case "references":
                _referenceDrafts = new ObservableCollection<ReferenceEditRow>(
                    _task.References.Select(reference => new ReferenceEditRow(reference)));
                ReferenceEditorList.ItemsSource = _referenceDrafts;
                break;
        }
        ApplyEditingState();
    }

    private void SaveSectionButton_Click(object sender, RoutedEventArgs e)
    {
        if (_task is null || sender is not Button { Tag: string section })
            return;

        var updated = _task.Copy();
        switch (section)
        {
            case "phases":
                PhaseEditorList.UpdateLayout();
                foreach (var dateInput in FindVisualChildren<DateEntryControl>(PhaseEditorList))
                {
                    if (!dateInput.TryCommitInput(out _))
                        return;
                }
                if (_phaseDrafts.Any(phase => string.IsNullOrWhiteSpace(phase.Name)
                    || phase.StartDate is null || phase.EndDate is null
                    || phase.EndDate.Value.Date < phase.StartDate.Value.Date))
                {
                    ShowInputError(
                        LocalizationService.GetText("단계 이름과 시작일·종료일을 확인해 주세요. 종료일은 시작일보다 빠를 수 없습니다."),
                        LocalizationService.GetText("기한 단계 확인"));
                    return;
                }
                updated.DeadlinePhases = new ObservableCollection<DeadlinePhase>(_phaseDrafts.Select(phase => phase.ToModel()));
                break;
            case "references":
                if (_referenceDrafts.Any(reference => string.IsNullOrWhiteSpace(reference.Description)
                    || string.IsNullOrWhiteSpace(reference.Location)))
                {
                    ShowInputError(LocalizationService.GetText("각 연결 항목의 별칭과 위치를 입력해 주세요."),
                        LocalizationService.GetText("연결 항목 확인"));
                    return;
                }
                if (_referenceDrafts.Any(reference => reference.Kind == TaskReferenceKind.Web
                    && (!Uri.TryCreate(reference.Location.Trim(), UriKind.Absolute, out var uri)
                        || uri.Scheme is not ("http" or "https"))))
                {
                    ShowInputError(LocalizationService.GetText("웹 링크는 http 또는 https 주소를 입력해 주세요."),
                        LocalizationService.GetText("연결 항목 확인"));
                    return;
                }
                updated.References = new ObservableCollection<TaskReference>(_referenceDrafts.Select(reference => reference.ToModel()));
                break;
            default:
                return;
        }

        updated.ModifiedAt = DateTime.Now;
        CommitChanges(section, updated);
    }

    private void CommitChanges(string section, WorkItem updated)
    {
        var previousSection = _editingSection;
        _editingSection = null;
        ApplyEditingState();
        if (SaveRequested?.Invoke(updated) == true)
            return;

        _editingSection = previousSection ?? section;
        ApplyEditingState();
    }

    private void CancelSectionButton_Click(object sender, RoutedEventArgs e)
    {
        _editingSection = null;
        ApplyEditingState();
    }

    private void AddPhaseButton_Click(object sender, RoutedEventArgs e)
    {
        if (_editingSection != "phases")
            return;
        _phaseDrafts.Add(new DeadlinePhaseEditRow());
    }

    private void DeletePhaseButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: DeadlinePhaseEditRow phase })
            _phaseDrafts.Remove(phase);
    }

    private void EditSubtaskButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: WorkItem item })
            SubtaskEditRequested?.Invoke(item);
    }

    private void BrowseReferenceButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: ReferenceEditRow reference })
            return;

        if (reference.Kind == TaskReferenceKind.File)
        {
            var dialog = new OpenFileDialog { Title = LocalizationService.GetText("업무 파일 선택"), Multiselect = false, CheckFileExists = true };
            var owner = Window.GetWindow(this);
            if ((owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner)) == true)
            {
                reference.Location = dialog.FileName;
                if (string.IsNullOrWhiteSpace(reference.Description))
                    reference.Description = Path.GetFileName(dialog.FileName);
            }
        }
        else if (reference.Kind == TaskReferenceKind.Folder)
        {
            var dialog = new OpenFolderDialog { Title = LocalizationService.GetText("업무 폴더 선택"), Multiselect = false };
            var owner = Window.GetWindow(this);
            if ((owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner)) == true)
            {
                reference.Location = dialog.FolderName;
                if (string.IsNullOrWhiteSpace(reference.Description))
                    reference.Description = new DirectoryInfo(dialog.FolderName).Name;
            }
        }
    }

    private void ApplyEditingState()
    {
        var isEditingSection = _editingSection is not null;
        var phases = _editingSection == "phases";
        var references = _editingSection == "references";

        LabelAssignmentPanel.IsEnabled = !isEditingSection;
        UpdateLabelAssignmentControls();
        DeadlinePhases.Visibility = phases ? Visibility.Collapsed : Visibility.Visible;
        NoPhasesText.Visibility = phases || _task?.DeadlinePhases.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
        PhaseEditorList.Visibility = phases ? Visibility.Visible : Visibility.Collapsed;
        PhaseActions.Visibility = phases ? Visibility.Visible : Visibility.Collapsed;
        PhasesEditButton.Visibility = isEditingSection ? Visibility.Collapsed : Visibility.Visible;
        References.Visibility = references ? Visibility.Collapsed : Visibility.Visible;
        References.IsEnabled = !isEditingSection;
        NoReferencesText.Visibility = references || _task?.References.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
        ReferenceEditorList.Visibility = references ? Visibility.Visible : Visibility.Collapsed;
        ReferenceActions.Visibility = references ? Visibility.Visible : Visibility.Collapsed;
        ReferencesEditButton.Visibility = isEditingSection ? Visibility.Collapsed : Visibility.Visible;
        TaskTitleText.IsHitTestVisible = !isEditingSection;
        TaskStatusText.IsHitTestVisible = !isEditingSection;
        TaskTypeText.IsHitTestVisible = !isEditingSection;
        ApplyInlineEditingState();
    }

    private static IReadOnlyList<WorkItemSubtaskRow> FlattenSubtasks(WorkItem root)
    {
        var rows = new List<WorkItemSubtaskRow>();
        var visited = new HashSet<Guid> { root.Id };
        AddChildren(root, 0, visited, rows);
        return rows;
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

    private static void AddChildren(
        WorkItem parent,
        int depth,
        ISet<Guid> visited,
        ICollection<WorkItemSubtaskRow> rows)
    {
        foreach (var child in parent.Children)
        {
            if (!visited.Add(child.Id))
                continue;

            rows.Add(new WorkItemSubtaskRow(child, depth));
            AddChildren(child, depth + 1, visited, rows);
        }
    }

    private void OpenReferenceButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: TaskReference reference })
            return;

        try
        {
            ReferenceLauncher.Open(reference);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException
                                   or UnauthorizedAccessException or System.ComponentModel.Win32Exception
                                   or System.Security.SecurityException)
        {
            ShowInputError(LocalizationService.GetErrorText(ex.Message), LocalizationService.GetText("연결 항목을 열 수 없습니다"));
        }
    }

    private void References_PreviewDragOver(object sender, DragEventArgs e)
    {
        var canAcceptDrop = _task is not null
            && _editingSection is null
            && e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = canAcceptDrop ? DragDropEffects.Link : DragDropEffects.None;
        e.Handled = true;
    }

    private void References_Drop(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (_task is null || _editingSection is not null
            || !e.Data.GetDataPresent(DataFormats.FileDrop)
            || !CommitPendingInlineField())
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        var droppedPaths = e.Data.GetData(DataFormats.FileDrop) as string[] ?? [];
        var additions = new List<TaskReference>();
        foreach (var droppedPath in droppedPaths)
        {
            if (TryCreateDroppedReference(droppedPath, out var reference) && reference is not null)
                additions.Add(reference);
        }

        if (additions.Count == 0)
        {
            e.Effects = DragDropEffects.None;
            return;
        }

        var updated = _task.Copy();
        var knownPaths = updated.References
            .Where(reference => reference.Kind is TaskReferenceKind.File or TaskReferenceKind.Folder)
            .Select(reference => NormalizeLocalPath(reference.Location))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var uniqueAdditions = additions
            .Where(reference => knownPaths.Add(NormalizeLocalPath(reference.Location)))
            .ToList();

        if (uniqueAdditions.Count == 0)
        {
            e.Effects = DragDropEffects.Link;
            return;
        }

        updated.References = new ObservableCollection<TaskReference>(
            updated.References.Concat(uniqueAdditions).Select(reference => reference.Copy()));
        updated.ModifiedAt = DateTime.Now;
        e.Effects = SaveRequested?.Invoke(updated) == true
            ? DragDropEffects.Link
            : DragDropEffects.None;
    }

    private void UnlinkReferenceButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: TaskReference reference }
            || _task is null
            || _editingSection is not null
            || !CommitPendingInlineField())
            return;

        var updated = _task.Copy();
        var index = updated.References.ToList().FindIndex(candidate => candidate.Id == reference.Id);
        if (index < 0)
            return;

        updated.References.RemoveAt(index);
        updated.ModifiedAt = DateTime.Now;
        SaveRequested?.Invoke(updated);
    }

    private static bool TryCreateDroppedReference(string path, out TaskReference? reference)
    {
        reference = null;
        if (string.IsNullOrWhiteSpace(path))
            return false;

        string normalizedPath;
        try
        {
            normalizedPath = NormalizeLocalPath(path);
        }
        catch (Exception exception) when (exception is ArgumentException
                                          or IOException
                                          or NotSupportedException
                                          or System.Security.SecurityException)
        {
            return false;
        }

        var isFolder = Directory.Exists(normalizedPath);
        if (!isFolder && !File.Exists(normalizedPath))
            return false;

        var name = isFolder
            ? new DirectoryInfo(normalizedPath).Name
            : Path.GetFileName(normalizedPath);
        reference = new TaskReference
        {
            Kind = isFolder ? TaskReferenceKind.Folder : TaskReferenceKind.File,
            Description = string.IsNullOrWhiteSpace(name) ? normalizedPath : name,
            Location = normalizedPath
        };
        return true;
    }

    private static string NormalizeLocalPath(string path)
    {
        try
        {
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        }
        catch (Exception exception) when (exception is ArgumentException
                                          or IOException
                                          or NotSupportedException
                                          or System.Security.SecurityException)
        {
            return path.Trim();
        }
    }

    private void ShowInputError(string message, string title) =>
        MessageBox.Show(Window.GetWindow(this), message, title, MessageBoxButton.OK, MessageBoxImage.Information);
}
