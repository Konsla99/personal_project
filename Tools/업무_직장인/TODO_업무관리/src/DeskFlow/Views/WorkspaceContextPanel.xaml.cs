using System.Windows;
using System.Windows.Controls;
using DeskFlow.Models;
using DeskFlow.Services;

namespace DeskFlow.Views;

public partial class WorkspaceContextPanel : UserControl
{
    public WorkspaceContextPanel() => InitializeComponent();

    public event EventHandler? CollapseRequested;

    private void CollapseButton_Click(object sender, RoutedEventArgs e)
        => CollapseRequested?.Invoke(this, EventArgs.Empty);

    public void SetContext(string pageName, IReadOnlyList<WorkItem> visibleItems, DateTime? selectedDate)
    {
        PageNameText.Text = pageName;
        var today = DateTime.Today;
        TodayCountText.Text = visibleItems.Count(item => !item.IsCompleted && item.DueDate?.Date == today).ToString();
        UpcomingCountText.Text = visibleItems.Count(item => !item.IsCompleted
            && item.DueDate?.Date >= today && item.DueDate?.Date <= today.AddDays(7)).ToString();
        OverdueCountText.Text = visibleItems.Count(item => item.IsOverdue(DateOnly.FromDateTime(today))).ToString();

        var showDateItems = selectedDate is DateTime;
        SummaryGrid.Visibility = showDateItems ? Visibility.Collapsed : Visibility.Visible;
        DateTasksSection.Visibility = showDateItems ? Visibility.Visible : Visibility.Collapsed;
        if (showDateItems && selectedDate is DateTime date)
        {
            SelectedDateText.Text = date.ToString("D", LocalizationService.Current.Culture);
            var dateItems = visibleItems.Where(item => IsVisibleOnDate(item, date))
                .OrderBy(item => item.DueDate ?? DateTime.MaxValue)
                .ThenBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            DateTasks.ItemsSource = dateItems;
            DateTaskCountText.Text = LocalizationService.Format("Context_SelectedDateTaskCount", dateItems.Count);
            NoDateTasksText.Visibility = dateItems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

    }

    private static bool IsVisibleOnDate(WorkItem item, DateTime date)
    {
        var day = date.Date;
        if (item.DeadlinePhases.Any(phase => phase.StartDate.Date <= day && phase.EndDate.Date >= day))
            return true;

        var start = item.StartDate?.Date ?? item.DueDate?.Date;
        var end = item.DueDate?.Date ?? item.StartDate?.Date;
        return start is DateTime startDate && end is DateTime endDate
            && startDate <= day && day <= endDate;
    }
}
