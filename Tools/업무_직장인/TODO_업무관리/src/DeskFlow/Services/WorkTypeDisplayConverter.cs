using System.Globalization;
using System.Windows.Data;

namespace DeskFlow.Services;

public sealed class WorkTypeDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => LocalizationService.GetWorkTypeDisplayName(value?.ToString());

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
