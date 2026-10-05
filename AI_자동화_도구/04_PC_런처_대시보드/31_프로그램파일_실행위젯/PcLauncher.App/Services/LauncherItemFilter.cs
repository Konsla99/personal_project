using PcLauncher.App.Models;

namespace PcLauncher.App.Services;

public static class LauncherItemFilter
{
    public static bool Matches(
        LauncherItemTypeFilter typeFilter,
        string? extensionQuery,
        LauncherItemKind kind,
        string targetPath)
    {
        var matchesType = typeFilter switch
        {
            LauncherItemTypeFilter.All => true,
            LauncherItemTypeFilter.Folder => kind == LauncherItemKind.Folder,
            LauncherItemTypeFilter.File => kind == LauncherItemKind.File,
            LauncherItemTypeFilter.Program => kind == LauncherItemKind.Program,
            _ => false
        };

        return matchesType && LauncherExtensionFilter.Matches(extensionQuery, kind, targetPath);
    }
}
