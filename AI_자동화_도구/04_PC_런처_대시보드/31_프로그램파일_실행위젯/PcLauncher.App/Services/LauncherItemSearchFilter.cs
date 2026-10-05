namespace PcLauncher.App.Services;

public static class LauncherItemSearchFilter
{
    public static bool Matches(string? query, string? alias, string targetPath)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var searchText = query.Trim();
        return (alias?.Contains(searchText, StringComparison.OrdinalIgnoreCase) ?? false)
            || targetPath.Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }
}
