namespace PcLauncher.App.Models;

public sealed record LauncherItem(
    Guid Id,
    Guid GroupId,
    LauncherItemKind Kind,
    string TargetPath,
    string? Alias,
    int SortOrder);
