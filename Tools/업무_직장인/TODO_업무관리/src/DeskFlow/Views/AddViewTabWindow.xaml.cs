using System.Windows;
using System.Windows.Controls;
using DeskFlow.Models;
using DeskFlow.Services;

namespace DeskFlow.Views;

public partial class AddViewTabWindow : Window
{
    public string ViewName { get; private set; } = string.Empty;
    public TaskViewKind ViewKind { get; private set; }

    public AddViewTabWindow()
    {
        InitializeComponent();
        Language = System.Windows.Markup.XmlLanguage.GetLanguage(LocalizationService.Current.Culture.IetfLanguageTag);
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        ViewName = NameBox.Text.Trim();
        if (ViewName.Length == 0)
        {
            MessageBox.Show(this, LocalizationService.GetText("탭 이름을 입력해 주세요."),
                LocalizationService.GetText("이름 확인"), MessageBoxButton.OK, MessageBoxImage.Information);
            NameBox.Focus();
            return;
        }

        var tag = (KindCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? nameof(TaskViewKind.List);
        ViewKind = Enum.Parse<TaskViewKind>(tag);
        DialogResult = true;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
