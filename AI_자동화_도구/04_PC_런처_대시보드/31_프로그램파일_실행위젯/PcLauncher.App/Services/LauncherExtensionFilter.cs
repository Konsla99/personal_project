using PcLauncher.App.Models;

namespace PcLauncher.App.Services;

public static class LauncherExtensionFilter
{
    public static bool Matches(string? query, LauncherItemKind kind, string targetPath)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        if (kind == LauncherItemKind.Folder)
        {
            return false;
        }

        var itemExtension = Path.GetExtension(targetPath);
        if (itemExtension.Length == 0)
        {
            return false;
        }

        return query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(extension => extension.StartsWith('.') ? extension : $".{extension}")
            .Any(extension => string.Equals(extension, itemExtension, StringComparison.OrdinalIgnoreCase));
    }
}
