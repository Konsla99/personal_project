using PcLauncher.App.Models;

namespace PcLauncher.App.Services;

public static class LocalPathValidator
{
    public static string NormalizeAndValidate(LauncherItemKind kind, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("경로를 입력해 주세요.", nameof(path));
        }

        var normalized = NormalizeLocalPath(path);
        var exists = kind == LauncherItemKind.Folder
            ? Directory.Exists(normalized)
            : File.Exists(normalized);

        if (!exists)
        {
            throw new FileNotFoundException("선택한 로컬 항목을 찾을 수 없습니다.", normalized);
        }

        return normalized;
    }

    public static bool IsAllowedLocalPath(string path)
    {
        try
        {
            _ = NormalizeLocalPath(path);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    public static string NormalizeLocalPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.StartsWith("\\\\", StringComparison.Ordinal))
        {
            throw new ArgumentException("로컬 드라이브 경로만 사용할 수 있습니다.", nameof(path));
        }

        var normalized = Path.GetFullPath(path.Trim());
        var root = Path.GetPathRoot(normalized);
        if (string.IsNullOrEmpty(root) || !Path.IsPathFullyQualified(normalized))
        {
            throw new ArgumentException("완전한 로컬 경로를 입력해 주세요.", nameof(path));
        }

        var drive = DriveInfo.GetDrives().FirstOrDefault(candidate =>
            string.Equals(candidate.Name, root, StringComparison.OrdinalIgnoreCase));

        if (drive is null || drive.DriveType == DriveType.Network)
        {
            throw new ArgumentException("네트워크 드라이브는 등록할 수 없습니다.", nameof(path));
        }

        return normalized;
    }
}
