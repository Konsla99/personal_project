using System.IO;
using System.Windows;
using DeskFlow.Services;

namespace DeskFlow;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        try
        {
            new MainWindow().Show();
        }
        catch (Exception ex) when (ex is InvalidDataException or UnauthorizedAccessException or IOException)
        {
            MessageBox.Show(
                LocalizationService.GetText("업무 파일을 읽을 수 없어 앱을 열지 않았습니다. 원본 데이터는 변경하지 않았습니다.")
                + "\n\n" + LocalizationService.GetErrorText(ex.Message),
                LocalizationService.GetText("Tavlo 데이터 오류"), MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(-1);
        }
    }
}
