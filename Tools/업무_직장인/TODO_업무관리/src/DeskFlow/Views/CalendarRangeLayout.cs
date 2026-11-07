using DeskFlow.Models;

namespace DeskFlow.Views;

public static class CalendarRangeLayout
{
    public static IReadOnlyList<CalendarOccurrence> BuildWeek(
        DateTime monday,
        IReadOnlyList<WorkItem> items,
        IReadOnlyDictionary<Guid, string> parentPaths)
    {
        var weekStart = StartOfWeek(monday);
        var weekEnd = weekStart.AddDays(6);
        var ranges = items
            .Select(item => TryGetTaskRange(item, out var start, out var end)
                ? new TaskRange(item, start, end)
                : null)
            .Where(range => range is not null && range.End >= weekStart && range.Start <= weekEnd)
            .Select(range => new TaskRange(
                range!.Item,
                range.Start < weekStart ? weekStart : range.Start,
                range.End > weekEnd ? weekEnd : range.End))
            .OrderBy(range => range.Start)
            .ThenBy(range => range.End)
            .ThenBy(range => range.Item.Title, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(range => range.Item.Id)
            .ToList();

        var laneEnds = new List<DateTime>();
        var occurrences = new List<CalendarOccurrence>(ranges.Count);
        foreach (var range in ranges)
        {
            var lane = laneEnds.FindIndex(lastEnd => lastEnd < range.Start);
            if (lane < 0)
            {
                lane = laneEnds.Count;
                laneEnds.Add(range.End);
            }
            else
            {
                laneEnds[lane] = range.End;
            }

            var span = (range.End - range.Start).Days + 1;
            var phaseColors = Enumerable.Range(0, span)
                .Select(offset => range.Item.DeadlinePhases.FirstOrDefault(phase =>
                    phase.StartDate.Date <= range.Start.AddDays(offset)
                    && phase.EndDate.Date >= range.Start.AddDays(offset))?.Color)
                .ToArray();

            occurrences.Add(new CalendarOccurrence
            {
                WorkItem = range.Item,
                StartDate = range.Start,
                EndDate = range.End,
                StartColumn = (range.Start - weekStart).Days,
                ColumnSpan = span,
                Lane = lane,
                ParentPath = parentPaths.GetValueOrDefault(range.Item.Id, string.Empty),
                DayPhaseColors = phaseColors
            });
        }

        return occurrences;
    }

    private static bool TryGetTaskRange(WorkItem item, out DateTime start, out DateTime end)
    {
        var taskStart = item.StartDate?.Date;
        var taskEnd = item.DueDate?.Date;
        if (taskStart is null && taskEnd is null)
        {
            if (item.DeadlinePhases.Count == 0)
            {
                start = default;
                end = default;
                return false;
            }

            taskStart = item.DeadlinePhases.Min(phase => phase.StartDate.Date);
            taskEnd = item.DeadlinePhases.Max(phase => phase.EndDate.Date);
        }
        else
        {
            taskStart ??= taskEnd;
            taskEnd ??= taskStart;
        }

        if (taskStart is not DateTime rangeStart || taskEnd is not DateTime rangeEnd || rangeEnd < rangeStart)
        {
            start = default;
            end = default;
            return false;
        }

        start = rangeStart;
        end = rangeEnd;
        return true;
    }

    private static DateTime StartOfWeek(DateTime date)
    {
        var daysSinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return date.Date.AddDays(-daysSinceMonday);
    }

    private sealed record TaskRange(WorkItem Item, DateTime Start, DateTime End);
}
