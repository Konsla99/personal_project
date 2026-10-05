using PcLauncher.App.Models;

namespace PcLauncher.App.Services;

public static class LauncherItemDropClassifier
{
    public static LauncherItemKind Resolve(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var trimmedPath = path.Trim();
        if (!Path.IsPathFullyQualified(trimmedPath))
        {
            throw new ArgumentException("드롭한 항목은 완전한 로컬 경로여야 합니다.", nameof(path));
        }

        var normalizedPath = LocalPathValidator.NormalizeLocalPath(trimmedPath);

        if (Directory.Exists(normalizedPath))
        {
            return LauncherItemKind.Folder;
        }

        var extension = Path.GetExtension(normalizedPath);
        return string.Equals(extension, ".exe", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".lnk", StringComparison.OrdinalIgnoreCase)
                ? LauncherItemKind.Program
                : LauncherItemKind.File;
    }
}
