using System.Windows;
using System.Windows.Controls;
using FormsColorDialog = System.Windows.Forms.ColorDialog;
using FormsDialogResult = System.Windows.Forms.DialogResult;
using DrawingColor = System.Drawing.Color;

namespace DeskFlow.Controls;

public partial class ColorPickerControl : UserControl
{
    public static readonly DependencyProperty SelectedColorProperty = DependencyProperty.Register(
        nameof(SelectedColor), typeof(string), typeof(ColorPickerControl),
        new FrameworkPropertyMetadata("#4968E8", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public string SelectedColor
    {
        get => (string)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public ColorPickerControl()
    {
        InitializeComponent();
    }

    private void TogglePalette_Click(object sender, RoutedEventArgs e)
    {
        PalettePopup.IsOpen = !PalettePopup.IsOpen;
    }

    private void PaletteColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string color })
            SelectedColor = color;

        PalettePopup.IsOpen = false;
    }

    private void ChooseCustomColor_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new FormsColorDialog { AllowFullOpen = true, FullOpen = true };
        if (System.Windows.Media.ColorConverter.ConvertFromString(SelectedColor)
            is System.Windows.Media.Color currentColor)
        {
            dialog.Color = DrawingColor.FromArgb(currentColor.R, currentColor.G, currentColor.B);
        }

        if (dialog.ShowDialog() == FormsDialogResult.OK)
        {
            SelectedColor = $"#{dialog.Color.R:X2}{dialog.Color.G:X2}{dialog.Color.B:X2}";
        }

        PalettePopup.IsOpen = false;
    }
}
