using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DeskFlow.Models;
using DeskFlow.Services;

namespace DeskFlow.Views;

public partial class CalendarView : UserControl, ITaskView
{
    private const double DateHeaderHeight = 34;
    private const double LaneHeight = 28;
    private IReadOnlyList<WorkItem> _items = [];
    private IReadOnlyDictionary<Guid, string> _parentPaths = new Dictionary<Guid, string>();
    private DateTime _selectedDate = DateTime.Today;
    private WorkItem? _selectedItem;
    private bool _isWeekMode;
    private readonly HashSet<Guid> _expandedItemIds = [];

    public WorkItem? SelectedItem => _selectedItem;
    public IReadOnlySet<Guid> ExpandedItemIds => _expandedItemIds;
    public DateTime? SelectedDate => _selectedDate;
    public event Action? SelectionChanged;

    public CalendarView()
    {
        InitializeComponent();
        RenderCalendar();
    }

    public void SetItems(
        IReadOnlyCollection<WorkItem> allItems,
        IReadOnlyCollection<WorkItem> filteredItems,
        IReadOnlyList<TaskStatusDefinition> statuses,
        int displayDepth)
    {
        var selectedId = _selectedItem?.Id;
        var items = WorkItemHierarchyService.GetDepthEligibleItems(allItems, filteredItems, displayDepth);
        _items = items;
        _parentPaths = WorkItemHierarchyService.GetParentPaths(items, allItems);
        _selectedItem = selectedId is Guid id
            ? items.FirstOrDefault(item => item.Id == id)
            : null;
        RenderCalendar();
    }

    public void SetSelectedItem(Guid? itemId)
    {
        var selected = itemId is Guid id ? _items.FirstOrDefault(item => item.Id == id) : null;
        if (itemId is not null && selected is null)
            return;

        _selectedItem = selected;
        RenderCalendar();
    }

    private void PreviousPeriod_Click(object sender, RoutedEventArgs e) =>
        ChangeSelectedDate(_isWeekMode ? _selectedDate.AddDays(-7) : _selectedDate.AddMonths(-1));

    private void NextPeriod_Click(object sender, RoutedEventArgs e) =>
        ChangeSelectedDate(_isWeekMode ? _selectedDate.AddDays(7) : _selectedDate.AddMonths(1));

    private void Today_Click(object sender, RoutedEventArgs e) => ChangeSelectedDate(DateTime.Today);

    private void MonthMode_Click(object sender, RoutedEventArgs e)
    {
        _isWeekMode = false;
        MonthModeButton.IsChecked = true;
        WeekModeButton.IsChecked = false;
        RenderCalendar();
    }

    private void WeekMode_Click(object sender, RoutedEventArgs e)
    {
        _isWeekMode = true;
        MonthModeButton.IsChecked = false;
        WeekModeButton.IsChecked = true;
        RenderCalendar();
    }

    private void DateCell_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: DateTime date })
            ChangeSelectedDate(date);
    }

    private void RangeBar_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: WorkItem item })
            return;

        if (_selectedItem?.Id == item.Id)
            return;

        _selectedItem = item;
        RenderCalendar();
        SelectionChanged?.Invoke();
    }

    private void ChangeSelectedDate(DateTime date)
    {
        date = date.Date;
        var dateChanged = _selectedDate != date;
        var hadSelection = _selectedItem is not null;
        if (!dateChanged && !hadSelection)
            return;

        _selectedDate = date;
        _selectedItem = null;
        RenderCalendar();
        SelectionChanged?.Invoke();
    }

    private void RenderCalendar()
    {
        PeriodText.Text = _isWeekMode
            ? BuildWeekTitle(StartOfWeek(_selectedDate))
            : _selectedDate.ToString("Y", LocalizationService.Current.Culture);

        var weekStarts = GetVisibleWeeks();
        CalendarWeeksPanel.Children.Clear();
        var visibleTaskIds = new HashSet<Guid>();
        foreach (var monday in weekStarts)
        {
            var occurrences = CalendarRangeLayout.BuildWeek(monday, _items, _parentPaths);
            foreach (var occurrence in occurrences)
                visibleTaskIds.Add(occurrence.WorkItem.Id);
            CalendarWeeksPanel.Children.Add(BuildWeekRow(monday, occurrences));
        }

        PeriodSummaryText.Text = LocalizationService.Format("Calendar_PeriodTaskCount", visibleTaskIds.Count);
    }

    private IReadOnlyList<DateTime> GetVisibleWeeks()
    {
        if (_isWeekMode)
            return [StartOfWeek(_selectedDate)];

        var firstOfMonth = new DateTime(_selectedDate.Year, _selectedDate.Month, 1);
        var lastOfMonth = firstOfMonth.AddMonths(1).AddDays(-1);
        var firstMonday = StartOfWeek(firstOfMonth);
        var lastMonday = StartOfWeek(lastOfMonth);
        var count = (lastMonday - firstMonday).Days / 7 + 1;
        return Enumerable.Range(0, count).Select(offset => firstMonday.AddDays(offset * 7)).ToList();
    }

    private Border BuildWeekRow(DateTime monday, IReadOnlyList<CalendarOccurrence> occurrences)
    {
        var laneCount = Math.Max(1, occurrences.Select(occurrence => occurrence.Lane + 1).DefaultIfEmpty(0).Max());
        var weekGrid = new Grid
        {
            Height = DateHeaderHeight + laneCount * LaneHeight,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Background = Brushes.White
        };
        for (var column = 0; column < 7; column++)
            weekGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        weekGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(DateHeaderHeight) });
        for (var lane = 0; lane < laneCount; lane++)
            weekGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(LaneHeight) });

        for (var dayOffset = 0; dayOffset < 7; dayOffset++)
        {
            var date = monday.AddDays(dayOffset).Date;
            var inSelectedMonth = date.Year == _selectedDate.Year && date.Month == _selectedDate.Month;
            var isSelected = date == _selectedDate.Date;
            var isToday = date == DateTime.Today;
            var background = isSelected ? BrushFromHex("#E9EDFF")
                : inSelectedMonth ? Brushes.White : BrushFromHex("#F8FAFC");

            var dateButton = new Button
            {
                Content = new TextBlock
                {
                    Text = date.Day.ToString(),
                    FontSize = 12,
                    FontWeight = isSelected || isToday ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = isToday ? BrushFromHex("#405ED0")
                        : dayOffset == 6 ? BrushFromHex("#C83C4B")
                        : inSelectedMonth ? BrushFromHex("#52627A")
                        : BrushFromHex("#A0AABA"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                },
                Tag = date,
                Background = background,
                Style = (Style)FindResource("CalendarDateButtonStyle"),
                ToolTip = date.ToString("D", LocalizationService.Current.Culture),
                Focusable = true
            };
            dateButton.Click += DateCell_Click;

            var headerCell = new Border
            {
                BorderBrush = BrushFromHex("#E7ECF3"),
                BorderThickness = new Thickness(0, 0, 1, 1),
                Background = background,
                Child = dateButton
            };
            Grid.SetRow(headerCell, 0);
            Grid.SetColumn(headerCell, dayOffset);
            weekGrid.Children.Add(headerCell);

            for (var lane = 0; lane < laneCount; lane++)
            {
                var laneCell = new Border
                {
                    BorderBrush = BrushFromHex("#EEF1F6"),
                    BorderThickness = new Thickness(0, 0, 1, 1),
                    Background = date == _selectedDate.Date ? BrushFromHex("#FBFCFF") : Brushes.White
                };
                Grid.SetRow(laneCell, lane + 1);
                Grid.SetColumn(laneCell, dayOffset);
                weekGrid.Children.Add(laneCell);
            }
        }

        foreach (var occurrence in occurrences)
            weekGrid.Children.Add(BuildRangeBar(occurrence));

        return new Border
        {
            Background = Brushes.White,
            BorderBrush = BrushFromHex("#E7ECF3"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 0, 0, 8),
            Child = weekGrid
        };
    }

    private Button BuildRangeBar(CalendarOccurrence occurrence)
    {
        var item = occurrence.WorkItem;
        var statusColor = item.StatusColorBrush;
        var labels = occurrence.LabelsText;
        var displayTitle = string.IsNullOrWhiteSpace(occurrence.ParentPath)
            ? occurrence.Title
            : $"{occurrence.ParentPath} › {occurrence.Title}";
        var summary = $"{displayTitle} · {occurrence.Type} · {occurrence.StatusLabel}"
                      + (labels.Length == 0 ? string.Empty : $" · {labels}");
        var content = new Grid { ClipToBounds = true };
        for (var offset = 0; offset < occurrence.ColumnSpan; offset++)
            content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var summaryText = new TextBlock
        {
            Text = summary,
            TextTrimming = TextTrimming.CharacterEllipsis,
            FontSize = 11,
            FontWeight = FontWeights.SemiBold,
            Foreground = item.IsOverdueToday ? BrushFromHex("#C83C4B") : statusColor,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 4)
        };
        Grid.SetColumnSpan(summaryText, occurrence.ColumnSpan);
        content.Children.Add(summaryText);

        for (var offset = 0; offset < occurrence.DayPhaseColors.Count; offset++)
        {
            if (string.IsNullOrWhiteSpace(occurrence.DayPhaseColors[offset]))
                continue;

            var phaseSegment = new Border
            {
                Background = BrushFromHex(occurrence.DayPhaseColors[offset]!),
                Height = 4,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 1, 0),
                IsHitTestVisible = false
            };
            Grid.SetColumn(phaseSegment, offset);
            content.Children.Add(phaseSegment);
        }

        var selected = _selectedItem?.Id == item.Id;
        var button = new Button
        {
            Tag = item,
            Content = content,
            Background = StatusTint(statusColor),
            Foreground = statusColor,
            BorderBrush = selected ? BrushFromHex("#26364D") : statusColor,
            BorderThickness = new Thickness(selected ? 2 : 1),
            Height = 26,
            Margin = new Thickness(2, 1, 2, 1),
            Style = (Style)FindResource("CalendarRangeBarStyle"),
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            VerticalContentAlignment = VerticalAlignment.Center,
            ToolTip = BuildToolTip(occurrence)
        };
        Grid.SetRow(button, occurrence.Lane + 1);
        Grid.SetColumn(button, occurrence.StartColumn);
        Grid.SetColumnSpan(button, occurrence.ColumnSpan);
        button.Click += RangeBar_Click;
        return button;
    }

    private static string BuildWeekTitle(DateTime monday) => LocalizationService.Format(
        "Calendar_DateRange",
        monday.ToString("d", LocalizationService.Current.Culture),
        monday.AddDays(6).ToString("d", LocalizationService.Current.Culture));

    private static string BuildToolTip(CalendarOccurrence occurrence)
    {
        var item = occurrence.WorkItem;
        var labels = occurrence.LabelsText.Length == 0 ? LocalizationService.Get("General_None") : occurrence.LabelsText;
        var culture = LocalizationService.Current.Culture;
        var start = item.StartDate?.ToString("d", culture) ?? LocalizationService.Get("General_NotSet");
        var due = item.DueDate?.ToString("d", culture) ?? LocalizationService.Get("General_NotSet");
        if (item.StartDate is null && item.DueDate is null && item.DeadlinePhases.Count > 0)
        {
            start = item.DeadlinePhases.Min(phase => phase.StartDate).ToString("d", culture);
            due = item.DeadlinePhases.Max(phase => phase.EndDate).ToString("d", culture);
        }

        var phaseLines = item.DeadlinePhases.Count == 0
            ? LocalizationService.Format("Calendar_PhasesSection", LocalizationService.Get("General_None"))
            : LocalizationService.Format("Calendar_PhasesSection", string.Join("\n", item.DeadlinePhases.Select(phase =>
                LocalizationService.Format("Calendar_PhaseItem", phase.Name,
                    phase.StartDate.ToString("d", culture), phase.EndDate.ToString("d", culture)))));
        var overdue = item.IsOverdueToday ? "\n" + LocalizationService.Get("Calendar_Overdue") : string.Empty;
        var parentPath = string.IsNullOrWhiteSpace(occurrence.ParentPath)
            ? string.Empty
            : "\n" + LocalizationService.Format("Calendar_ParentTask", occurrence.ParentPath);
        return LocalizationService.Format("Calendar_TaskTooltip", item.Title, parentPath, item.TypeDisplay,
            item.StatusLabel, labels, start, due, overdue, phaseLines);
    }

    private static DateTime StartOfWeek(DateTime date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-daysSinceMonday);
    }

    private static Brush StatusTint(Brush brush)
    {
        var color = brush is SolidColorBrush solid ? solid.Color : Color.FromRgb(73, 104, 232);
        return new SolidColorBrush(Color.FromArgb(0x24, color.R, color.G, color.B));
    }

    private static Brush BrushFromHex(string color)
    {
        try
        {
            if (ColorConverter.ConvertFromString(color) is Color parsed)
                return new SolidColorBrush(parsed);
        }
        catch (FormatException)
        {
        }

        return Brushes.Transparent;
    }
}
