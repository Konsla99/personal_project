namespace PcLauncher.App.Models;

public sealed record LauncherCatalog(
    List<LauncherGroup> Groups,
    List<LauncherItem> Items,
    bool AlwaysOnTop = false)
{
    public static LauncherCatalog CreateDefault() => new(
        [new LauncherGroup(Guid.NewGuid(), "기본", 0)],
        [],
        false);
}
