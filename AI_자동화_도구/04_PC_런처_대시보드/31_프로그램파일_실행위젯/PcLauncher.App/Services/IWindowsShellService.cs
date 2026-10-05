using System.Windows.Media;

namespace PcLauncher.App.Services;

public interface IWindowsShellService
{
    Task<ImageSource?> GetIconAsync(string targetPath, bool isFolder, CancellationToken cancellationToken = default);
    void Open(string targetPath);
    void ShowInExplorer(string targetPath);
}
