using System.Text.Json.Serialization;
using System.Windows.Media;

namespace DeskFlow.Models;

public sealed class TaskLabel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#4968E8";

    [JsonIgnore]
    public Brush ColorBrush
    {
        get
        {
            try
            {
                return new SolidColorBrush((Color)ColorConverter.ConvertFromString(Color));
            }
            catch (FormatException)
            {
                return new SolidColorBrush(Colors.SlateBlue);
            }
        }
    }
}
