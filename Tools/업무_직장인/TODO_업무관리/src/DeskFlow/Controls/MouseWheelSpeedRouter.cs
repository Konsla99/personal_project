using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace DeskFlow.Controls;

internal static class MouseWheelSpeedRouter
{
    public static void ApplyMultiplier(MouseWheelEventArgs originalEvent, int multiplier)
        => ApplyMultiplier(originalEvent, multiplier, handleOriginalEvent: false, handleEventWhenTargetIs: null);

    public static void ApplyMultiplierAndHandle(MouseWheelEventArgs originalEvent, int multiplier)
        => ApplyMultiplier(originalEvent, multiplier, handleOriginalEvent: true, handleEventWhenTargetIs: null);

    public static void ApplyMultiplierAndHandle(
        MouseWheelEventArgs originalEvent,
        int multiplier,
        ScrollViewer scrollViewer)
        => ApplyMultiplier(
            originalEvent,
            multiplier,
            handleOriginalEvent: true,
            handleEventWhenTargetIs: null,
            targetScrollViewer: scrollViewer);

    public static void ApplyMultiplierForOuterViewer(
        MouseWheelEventArgs originalEvent,
        int multiplier,
        ScrollViewer outerScrollViewer)
        => ApplyMultiplier(
            originalEvent,
            multiplier,
            handleOriginalEvent: false,
            handleEventWhenTargetIs: outerScrollViewer);

    private static void ApplyMultiplier(
        MouseWheelEventArgs originalEvent,
        int multiplier,
        bool handleOriginalEvent,
        ScrollViewer? handleEventWhenTargetIs,
        ScrollViewer? targetScrollViewer = null)
    {
        if (originalEvent.Handled
            || originalEvent.Delta == 0
            || multiplier <= 1
            || originalEvent.OriginalSource is not DependencyObject source)
            return;

        var scrollViewer = targetScrollViewer ?? FindNearestScrollViewer(source);
        if (scrollViewer is null)
            return;

        var wheelScrollLines = SystemParameters.WheelScrollLines;
        if (wheelScrollLines == 0)
            return;

        if (handleEventWhenTargetIs is not null
            && !ReferenceEquals(scrollViewer, handleEventWhenTargetIs)
            && !CanScrollVertically(scrollViewer, originalEvent.Delta))
        {
            scrollViewer = handleEventWhenTargetIs;
            handleOriginalEvent = true;
        }

        var suppressOriginalRoute = handleOriginalEvent
            || ReferenceEquals(scrollViewer, handleEventWhenTargetIs);
        var wheelSteps = suppressOriginalRoute ? multiplier : multiplier - 1;
        ApplyAdditionalScroll(scrollViewer, originalEvent.Delta, wheelSteps, wheelScrollLines);
        if (suppressOriginalRoute)
            originalEvent.Handled = true;
    }

    private static bool CanScrollVertically(ScrollViewer scrollViewer, int delta)
        => delta < 0
            ? scrollViewer.VerticalOffset < scrollViewer.ScrollableHeight
            : scrollViewer.VerticalOffset > 0;

    private static ScrollViewer? FindNearestScrollViewer(DependencyObject source)
    {
        // ComboBox wheels change selection rather than scrolling the containing form.
        for (var current = source; current is not null; current = GetParent(current))
        {
            if (current is ComboBox)
                return null;
        }

        for (var current = source; current is not null; current = GetParent(current))
        {
            if (current is ScrollViewer scrollViewer)
                return scrollViewer;

            if (current is TextBoxBase || current is DataGrid || current is TreeView)
            {
                var nestedScrollViewer = FindDescendantScrollViewer(current);
                if (nestedScrollViewer is not null)
                    return nestedScrollViewer;
            }
        }

        return null;
    }

    public static ScrollViewer? FindDescendantScrollViewer(DependencyObject root)
    {
        if (root is ScrollViewer scrollViewer)
            return scrollViewer;

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var result = FindDescendantScrollViewer(VisualTreeHelper.GetChild(root, index));
            if (result is not null)
                return result;
        }

        return null;
    }

    private static DependencyObject? GetParent(DependencyObject child)
        => child switch
        {
            ContentElement contentElement => ContentOperations.GetParent(contentElement)
                ?? (contentElement as FrameworkContentElement)?.Parent,
            Visual or Visual3D => VisualTreeHelper.GetParent(child),
            _ => LogicalTreeHelper.GetParent(child)
        };

    private static void ApplyAdditionalScroll(
        ScrollViewer scrollViewer,
        int delta,
        int additionalWheelSteps,
        int wheelScrollLines)
    {
        for (var step = 0; step < additionalWheelSteps; step++)
        {
            if (wheelScrollLines < 0)
            {
                if (delta < 0)
                    scrollViewer.PageDown();
                else
                    scrollViewer.PageUp();
                continue;
            }

            for (var line = 0; line < wheelScrollLines; line++)
            {
                if (delta < 0)
                    scrollViewer.LineDown();
                else
                    scrollViewer.LineUp();
            }
        }
    }
}
