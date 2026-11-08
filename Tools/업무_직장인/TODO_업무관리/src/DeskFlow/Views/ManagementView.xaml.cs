using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using DeskFlow.Models;
using DeskFlow.Services;

namespace DeskFlow.Views;

public partial class ManagementView : UserControl
{
    private string _baselineSnapshot = string.Empty;

    public WorkspaceData DraftWorkspace { get; private set; } = new();
    public bool IsDirty => !string.Equals(_baselineSnapshot, CreateSnapshot(DraftWorkspace), StringComparison.Ordinal);

    public event Action<WorkspaceData>? SaveRequested;
    public event Action? CancelRequested;

    public ManagementView(WorkspaceData source)
    {
        InitializeComponent();
        ResetDraft(source);
    }

    public void RefreshLocalizedText()
    {
        TypeList.Items.Refresh();
        StatusList.Items.Refresh();
        StatusReplacementCombo.Items.Refresh();
        UpdateTypeControls();
        UpdateStatusControls();
        UpdateLabelControls();
        UpdateDraftStatus();
    }

    public void ResetDraft(WorkspaceData source)
    {
        DraftWorkspace = CopyWorkspace(source);
        DraftWorkspace.BindStatusDefinitions();
        _baselineSnapshot = CreateSnapshot(DraftWorkspace);
        TypeList.ItemsSource = DraftWorkspace.WorkTypes;
        StatusList.ItemsSource = DraftWorkspace.Statuses;
        LabelList.ItemsSource = DraftWorkspace.Labels;
        TypeList.SelectedItem = null;
        StatusList.SelectedItem = null;
        LabelList.SelectedItem = null;
        TypeNameBox.Clear();
        StatusNameBox.Clear();
        StatusColorPicker.SelectedColor = "#4968E8";
        StatusIsCompletedCheckBox.IsChecked = false;
        LabelNameBox.Clear();
        LabelColorPicker.SelectedColor = "#4968E8";
        UpdateTypeControls();
        UpdateStatusControls();
        UpdateLabelControls();
        RefreshStatusReplacementOptions();
        UpdateEmptyHints();
        UpdateDraftStatus();
    }

    private static WorkspaceData CopyWorkspace(WorkspaceData source) => source.Copy();

    private static string CreateSnapshot(WorkspaceData workspace) => JsonSerializer.Serialize(new
    {
        workspace.WorkTypes,
        Statuses = workspace.Statuses.Select(status => new
        {
            status.Id,
            status.Name,
            status.Color,
            status.IsCompleted
        }).ToArray(),
        Labels = workspace.Labels.Select(label => new { label.Id, label.Name, label.Color }).ToArray(),
        WorkItems = workspace.WorkItems.Select(item => new
        {
            item.Id,
            item.Type,
            item.Status,
            Labels = item.Labels.ToArray()
        }).ToArray(),
        ViewTabs = workspace.ViewTabs.Select(tab => new
        {
            tab.Id,
            tab.TypeFilter,
            tab.LabelFilter,
            tab.StatusFilter
        }).ToArray()
    });

    private void AddStatus_Click(object sender, RoutedEventArgs e)
    {
        var name = StatusNameBox.Text.Trim();
        if (!TryValidateStatusName(name, exceptId: null))
            return;

        var status = new TaskStatusDefinition
        {
            Id = $"custom-{Guid.NewGuid():N}",
            Name = name,
            Color = StatusColorPicker.SelectedColor,
            IsCompleted = StatusIsCompletedCheckBox.IsChecked == true
        };
        DraftWorkspace.Statuses.Add(status);
        StatusList.SelectedItem = status;
        UpdateStatusEmptyHint();
        ShowFeedback("업무 상태를 추가했습니다.");
        UpdateDraftStatus();
    }

    private void NewStatus_Click(object sender, RoutedEventArgs e)
    {
        StatusList.SelectedItem = null;
        StatusNameBox.Clear();
        StatusColorPicker.SelectedColor = "#4968E8";
        StatusIsCompletedCheckBox.IsChecked = false;
        RefreshStatusReplacementOptions();
        UpdateStatusControls();
        ClearFeedback();
        StatusNameBox.Focus();
    }

    private void UpdateStatus_Click(object sender, RoutedEventArgs e)
    {
        if (StatusList.SelectedItem is not TaskStatusDefinition selected)
            return;

        var name = StatusNameBox.Text.Trim();
        if (!TryValidateStatusName(name, selected.Id))
            return;

        var wasCompleted = selected.IsCompleted;
        var isCompleted = StatusIsCompletedCheckBox.IsChecked == true;
        if (selected.IsCompleted && !isCompleted
            && DraftWorkspace.Statuses.Count(status => status.IsCompleted) <= 1)
        {
            ShowFeedback("완료 처리 상태는 최소 하나 유지해야 합니다.");
            return;
        }

        selected.Name = name;
        selected.Color = StatusColorPicker.SelectedColor;
        selected.IsCompleted = isCompleted;
        if (wasCompleted != isCompleted)
        {
            var completedAt = isCompleted ? DateTime.Now : (DateTime?)null;
            foreach (var item in DraftWorkspace.WorkItems.Where(item =>
                         string.Equals(item.Status, selected.Id, StringComparison.OrdinalIgnoreCase)))
                item.CompletedAt = completedAt;
        }
        DraftWorkspace.BindStatusDefinitions();
        StatusList.Items.Refresh();
        RefreshStatusReplacementOptions();
        ShowFeedback("상태 이름·색상·완료 처리를 수정했습니다.");
        UpdateDraftStatus();
    }

    private void DeleteStatus_Click(object sender, RoutedEventArgs e)
    {
        if (StatusList.SelectedItem is not TaskStatusDefinition selected)
            return;
        if (selected.IsCompleted && DraftWorkspace.Statuses.Count(status => status.IsCompleted) <= 1)
        {
            ShowFeedback("완료 처리 상태는 최소 하나 유지해야 합니다.");
            return;
        }

        var isUsed = IsStatusInUse(selected);
        var replacement = isUsed ? StatusReplacementCombo.SelectedItem as TaskStatusDefinition : null;
        if (isUsed && replacement is null)
        {
            ShowFeedback("업무나 저장 뷰에서 사용 중인 상태입니다. 대체 상태를 선택해 주세요.");
            StatusReplacementCombo.Focus();
            return;
        }

        if (replacement is not null)
        {
            foreach (var item in DraftWorkspace.WorkItems.Where(item =>
                         item.Status.Equals(selected.Id, StringComparison.OrdinalIgnoreCase)))
            {
                item.Status = replacement.Id;
                if (replacement.IsCompleted && !selected.IsCompleted)
                    item.CompletedAt = DateTime.Now;
                else if (!replacement.IsCompleted)
                    item.CompletedAt = null;
            }
            foreach (var tab in DraftWorkspace.ViewTabs.Where(tab =>
                         string.Equals(tab.StatusFilter, selected.Id, StringComparison.OrdinalIgnoreCase)))
                tab.StatusFilter = replacement.Id;
        }

        DraftWorkspace.Statuses.Remove(selected);
        DraftWorkspace.BindStatusDefinitions();
        StatusList.SelectedItem = null;
        StatusNameBox.Clear();
        StatusColorPicker.SelectedColor = "#4968E8";
        StatusIsCompletedCheckBox.IsChecked = false;
        UpdateStatusEmptyHint();
        UpdateStatusControls();
        ShowFeedback(replacement is null
            ? "사용 중이지 않은 업무 상태를 삭제했습니다."
            : LocalizationService.Format("Management_StatusReplacementDeleted", replacement.Name));
        UpdateDraftStatus();
    }

    private bool TryValidateStatusName(string name, string? exceptId)
    {
        if (name.Length == 0)
        {
            ShowFeedback("상태 이름을 입력해 주세요.");
            StatusNameBox.Focus();
            return false;
        }
        if (DraftWorkspace.Statuses.Any(status => status.Id != exceptId
                && status.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase)))
        {
            ShowFeedback("같은 이름의 상태가 이미 있습니다.");
            StatusNameBox.Focus();
            return false;
        }
        return true;
    }

    private bool IsStatusInUse(TaskStatusDefinition status) =>
        DraftWorkspace.WorkItems.Any(item => item.Status.Equals(status.Id, StringComparison.OrdinalIgnoreCase))
        || DraftWorkspace.ViewTabs.Any(tab => string.Equals(tab.StatusFilter, status.Id, StringComparison.OrdinalIgnoreCase));

    private void StatusList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (StatusList.SelectedItem is TaskStatusDefinition status)
        {
            StatusNameBox.Text = status.Name;
            StatusColorPicker.SelectedColor = status.Color;
            StatusIsCompletedCheckBox.IsChecked = status.IsCompleted;
        }
        else
        {
            StatusNameBox.Clear();
            StatusColorPicker.SelectedColor = "#4968E8";
            StatusIsCompletedCheckBox.IsChecked = false;
        }
        StatusReplacementCombo.SelectedItem = null;
        RefreshStatusReplacementOptions();
        UpdateStatusControls();
        ClearFeedback();
    }

    private void StatusReplacementCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateStatusControls();
        ClearFeedback();
    }

    private void RefreshStatusReplacementOptions()
    {
        var selected = StatusList.SelectedItem as TaskStatusDefinition;
        var isUsed = selected is not null && IsStatusInUse(selected);
        var previousId = (StatusReplacementCombo.SelectedItem as TaskStatusDefinition)?.Id;
        StatusReplacementPanel.Visibility = isUsed ? Visibility.Visible : Visibility.Collapsed;
        StatusReplacementCombo.ItemsSource = selected is null
            ? null
            : DraftWorkspace.Statuses.Where(status => status.Id != selected.Id).ToList();
        StatusReplacementCombo.SelectedItem = (StatusReplacementCombo.ItemsSource as IEnumerable<TaskStatusDefinition>)?
            .FirstOrDefault(status => status.Id == previousId);
        StatusReplacementCombo.IsEnabled = isUsed;
    }

    private void UpdateStatusControls()
    {
        var selected = StatusList.SelectedItem as TaskStatusDefinition;
        var hasSelection = selected is not null;
        StatusEditorTitle.Text = LocalizationService.GetText(hasSelection ? "상태 편집" : "상태 추가");
        NewStatusButton.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        AddStatusButton.Visibility = hasSelection ? Visibility.Collapsed : Visibility.Visible;
        UpdateStatusButton.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        DeleteStatusButton.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        StatusManagementHint.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        UpdateStatusButton.IsEnabled = hasSelection;
        if (selected is null)
        {
            DeleteStatusButton.IsEnabled = false;
            return;
        }

        var hasAnotherCompleted = !selected.IsCompleted
            || DraftWorkspace.Statuses.Any(status => status.IsCompleted && status.Id != selected.Id);
        var replacementRequired = IsStatusInUse(selected);
        var hasReplacement = StatusReplacementCombo.SelectedItem is TaskStatusDefinition;
        DeleteStatusButton.IsEnabled = hasAnotherCompleted && (!replacementRequired || hasReplacement);
    }

    private void UpdateStatusEmptyHint() =>
        StatusEmptyHint.Visibility = DraftWorkspace.Statuses.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    private void AddType_Click(object sender, RoutedEventArgs e)
    {
        var name = TypeNameBox.Text.Trim();
        if (name.Length == 0)
        {
            ShowFeedback("유형 이름을 입력해 주세요.");
            TypeNameBox.Focus();
            return;
        }
        if (DraftWorkspace.WorkTypes.Any(type => type.Equals(name, StringComparison.CurrentCultureIgnoreCase)))
        {
            ShowFeedback("같은 이름의 유형이 이미 있습니다.");
            TypeNameBox.Focus();
            return;
        }

        DraftWorkspace.WorkTypes.Add(name);
        TypeList.SelectedItem = name;
        UpdateEmptyHints();
        UpdateDraftStatus();
    }

    private void NewType_Click(object sender, RoutedEventArgs e)
    {
        TypeList.SelectedItem = null;
        TypeNameBox.Clear();
        UpdateTypeControls();
        ClearFeedback();
        TypeNameBox.Focus();
    }

    private void RenameType_Click(object sender, RoutedEventArgs e)
    {
        if (TypeList.SelectedItem is not string oldName)
            return;

        var newName = TypeNameBox.Text.Trim();
        if (newName.Length == 0)
        {
            ShowFeedback("변경할 유형 이름을 입력해 주세요.");
            TypeNameBox.Focus();
            return;
        }
        if (DraftWorkspace.WorkTypes.Any(type => !type.Equals(oldName, StringComparison.CurrentCultureIgnoreCase)
                                                && type.Equals(newName, StringComparison.CurrentCultureIgnoreCase)))
        {
            ShowFeedback("같은 이름의 유형이 이미 있습니다.");
            TypeNameBox.Focus();
            return;
        }

        var index = DraftWorkspace.WorkTypes.IndexOf(oldName);
        DraftWorkspace.WorkTypes[index] = newName;
        foreach (var item in DraftWorkspace.WorkItems.Where(item => item.Type.Equals(oldName, StringComparison.CurrentCultureIgnoreCase)))
            item.Type = newName;
        foreach (var tab in DraftWorkspace.ViewTabs.Where(tab => tab.TypeFilter?.Equals(oldName, StringComparison.CurrentCultureIgnoreCase) == true))
            tab.TypeFilter = newName;

        TypeList.SelectedItem = newName;
        TypeNameBox.Text = newName;
        ShowFeedback("유형 이름과 연결된 업무·저장 뷰를 변경했습니다.");
        UpdateDraftStatus();
    }

    private void DeleteType_Click(object sender, RoutedEventArgs e)
    {
        if (TypeList.SelectedItem is not string name || DraftWorkspace.WorkTypes.Count <= 1)
            return;

        DraftWorkspace.WorkTypes.Remove(name);
        var fallbackType = DraftWorkspace.WorkTypes.First();
        foreach (var item in DraftWorkspace.WorkItems.Where(item => item.Type.Equals(name, StringComparison.CurrentCultureIgnoreCase)))
            item.Type = fallbackType;
        foreach (var tab in DraftWorkspace.ViewTabs.Where(tab => tab.TypeFilter?.Equals(name, StringComparison.CurrentCultureIgnoreCase) == true))
            tab.TypeFilter = null;

        TypeList.SelectedItem = null;
        TypeNameBox.Clear();
        UpdateTypeControls();
        UpdateEmptyHints();
        ShowFeedback(LocalizationService.Format("Management_TypeFallbackDeleted", fallbackType));
        UpdateDraftStatus();
    }

    private void TypeList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        TypeNameBox.Text = TypeList.SelectedItem as string ?? string.Empty;
        UpdateTypeControls();
        ClearFeedback();
    }

    private void AddLabel_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetLabelName(out var name))
            return;
        if (DraftWorkspace.Labels.Any(label => label.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase)))
        {
            ShowFeedback("같은 이름의 라벨이 이미 있습니다.");
            LabelNameBox.Focus();
            return;
        }

        var label = new TaskLabel { Name = name, Color = LabelColorPicker.SelectedColor };
        DraftWorkspace.Labels.Add(label);
        LabelList.SelectedItem = label;
        UpdateEmptyHints();
        ShowFeedback("라벨을 목록에 추가했습니다.");
        UpdateDraftStatus();
    }

    private void NewLabel_Click(object sender, RoutedEventArgs e)
    {
        LabelList.SelectedItem = null;
        LabelNameBox.Clear();
        LabelColorPicker.SelectedColor = "#4968E8";
        UpdateLabelControls();
        ClearFeedback();
        LabelNameBox.Focus();
    }

    private void UpdateLabel_Click(object sender, RoutedEventArgs e)
    {
        if (LabelList.SelectedItem is not TaskLabel selected || !TryGetLabelName(out var name))
            return;
        if (DraftWorkspace.Labels.Any(label => label.Id != selected.Id
                                              && label.Name.Equals(name, StringComparison.CurrentCultureIgnoreCase)))
        {
            ShowFeedback("같은 이름의 라벨이 이미 있습니다.");
            LabelNameBox.Focus();
            return;
        }

        var oldName = selected.Name;
        selected.Name = name;
        selected.Color = LabelColorPicker.SelectedColor;
        foreach (var item in DraftWorkspace.WorkItems)
        {
            for (var index = 0; index < item.Labels.Count; index++)
            {
                if (item.Labels[index].Equals(oldName, StringComparison.CurrentCultureIgnoreCase))
                    item.Labels[index] = name;
            }
        }
        foreach (var tab in DraftWorkspace.ViewTabs.Where(tab => tab.LabelFilter?.Equals(oldName, StringComparison.CurrentCultureIgnoreCase) == true))
            tab.LabelFilter = name;

        LabelList.Items.Refresh();
        LabelList.SelectedItem = selected;
        ShowFeedback("라벨 이름·색상과 연결된 업무·저장 뷰를 변경했습니다.");
        UpdateDraftStatus();
    }

    private void DeleteLabel_Click(object sender, RoutedEventArgs e)
    {
        if (LabelList.SelectedItem is not TaskLabel selected)
            return;

        var name = selected.Name;
        DraftWorkspace.Labels.Remove(selected);
        foreach (var item in DraftWorkspace.WorkItems)
        {
            item.Labels = new ObservableCollection<string>(item.Labels.Where(label =>
                !label.Equals(name, StringComparison.CurrentCultureIgnoreCase)));
        }
        foreach (var tab in DraftWorkspace.ViewTabs.Where(tab => tab.LabelFilter?.Equals(name, StringComparison.CurrentCultureIgnoreCase) == true))
            tab.LabelFilter = null;

        LabelList.SelectedItem = null;
        LabelNameBox.Clear();
        LabelColorPicker.SelectedColor = "#4968E8";
        UpdateLabelControls();
        UpdateEmptyHints();
        ShowFeedback("라벨 연결을 업무에서 제거하고 저장 뷰 필터를 해제했습니다.");
        UpdateDraftStatus();
    }

    private void LabelList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LabelList.SelectedItem is TaskLabel label)
        {
            LabelNameBox.Text = label.Name;
            LabelColorPicker.SelectedColor = label.Color;
        }
        else
        {
            LabelNameBox.Clear();
            LabelColorPicker.SelectedColor = "#4968E8";
        }

        UpdateLabelControls();
        ClearFeedback();
    }

    private bool TryGetLabelName(out string name)
    {
        name = LabelNameBox.Text.Trim();
        if (name.Length > 0)
            return true;

        ShowFeedback("라벨 이름을 입력해 주세요.");
        LabelNameBox.Focus();
        return false;
    }

    private void UpdateTypeControls()
    {
        var hasSelection = TypeList.SelectedItem is string;
        TypeEditorTitle.Text = LocalizationService.GetText(hasSelection ? "유형 편집" : "유형 추가");
        NewTypeButton.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        AddTypeButton.Visibility = hasSelection ? Visibility.Collapsed : Visibility.Visible;
        RenameTypeButton.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        DeleteTypeButton.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        TypeManagementHint.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        RenameTypeButton.IsEnabled = hasSelection;
        DeleteTypeButton.IsEnabled = hasSelection && DraftWorkspace.WorkTypes.Count > 1;
    }

    private void UpdateLabelControls()
    {
        var hasSelection = LabelList.SelectedItem is TaskLabel;
        LabelEditorTitle.Text = LocalizationService.GetText(hasSelection ? "라벨 편집" : "라벨 추가");
        NewLabelButton.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        AddLabelButton.Visibility = hasSelection ? Visibility.Collapsed : Visibility.Visible;
        UpdateLabelButton.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        DeleteLabelButton.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        LabelManagementHint.Visibility = hasSelection ? Visibility.Visible : Visibility.Collapsed;
        UpdateLabelButton.IsEnabled = hasSelection;
        DeleteLabelButton.IsEnabled = hasSelection;
    }

    private void UpdateEmptyHints()
    {
        TypeEmptyHint.Visibility = DraftWorkspace.WorkTypes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        LabelEmptyHint.Visibility = DraftWorkspace.Labels.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateStatusEmptyHint();
    }

    private void UpdateDraftStatus()
    {
        var isDirty = IsDirty;
        DraftStatusText.Text = LocalizationService.GetText(isDirty
            ? "저장되지 않은 변경사항이 있습니다."
            : "모든 변경사항이 저장되어 있습니다.");
        DraftStatusText.Foreground = isDirty
            ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(161, 98, 7))
            : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(113, 128, 150));
        SaveButton.IsEnabled = isDirty;
    }

    private void ShowFeedback(string message)
    {
        DraftStatusText.Text = LocalizationService.GetText(message);
        DraftStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(64, 94, 208));
    }

    private void ClearFeedback()
    {
        if (IsLoaded)
            UpdateDraftStatus();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e) => SaveRequested?.Invoke(DraftWorkspace);

    private void CancelButton_Click(object sender, RoutedEventArgs e) => CancelRequested?.Invoke();
}
