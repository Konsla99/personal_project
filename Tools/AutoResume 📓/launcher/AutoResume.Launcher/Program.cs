using System.Diagnostics;
using System.Drawing;

namespace AutoResume.Launcher;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LauncherContext(args));
    }
}

internal sealed class LauncherContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly LocalAppHost _host = new();
    private readonly bool _noBrowser;
    private bool _ownsServer;
    private bool _exiting;

    public LauncherContext(string[] args)
    {
        _noBrowser = args.Any(argument => string.Equals(argument, "--no-browser", StringComparison.OrdinalIgnoreCase));
        var menu = new ContextMenuStrip();
        menu.Items.Add("AutoResume 열기", null, (_, _) => OpenBrowser());
        menu.Items.Add("서버 종료", null, async (_, _) => await ExitAsync());
        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "AutoResume 로컬 앱",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _trayIcon.DoubleClick += (_, _) => OpenBrowser();
        _ = StartAsync();
    }

    private async Task StartAsync()
    {
        try
        {
            _ownsServer = await _host.StartOrAttachAsync();
            if (!_noBrowser) OpenBrowser();
            if (_ownsServer)
            {
                _trayIcon.ShowBalloonTip(2500, "AutoResume 실행", "localhost에서 앱을 실행했습니다. 알림 영역 메뉴에서 종료할 수 있습니다.", ToolTipIcon.Info);
                return;
            }

            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            ExitThread();
        }
        catch (Exception error)
        {
            MessageBox.Show(
                $"AutoResume을 시작하지 못했습니다.\n\n{error.Message}",
                "AutoResume 시작 오류",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            await ExitAsync();
        }
    }

    private void OpenBrowser()
    {
        try
        {
            Process.Start(new ProcessStartInfo(LocalAppHost.AppUrl) { UseShellExecute = true });
        }
        catch (Exception error)
        {
            MessageBox.Show($"브라우저를 열지 못했습니다.\n\n{error.Message}", "AutoResume 브라우저 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ExitAsync()
    {
        if (_exiting) return;
        _exiting = true;
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        if (_ownsServer) await _host.StopAsync();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _trayIcon.Dispose();
            if (_ownsServer) _host.Dispose();
        }
        base.Dispose(disposing);
    }
}
