using System.IO;
using System.Text.Json;

namespace DeskFlow.Services;

public sealed record UserInterfaceSettings
{
    public const double DefaultTaskDetailsPanelWidth = 320;
    public const double MinimumTaskDetailsPanelWidth = 240;
    public const double MaximumTaskDetailsPanelWidth = 500;

    public string LanguageCode { get; init; } = "ko";
    public bool IsWorkspaceContextPanelCollapsed { get; init; }
    public bool IsTaskDetailsPanelCollapsed { get; init; }
    public double TaskDetailsPanelWidth { get; init; } = DefaultTaskDetailsPanelWidth;
}

public sealed class JsonUserInterfaceSettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _path;

    public JsonUserInterfaceSettingsStore(string? path = null)
    {
        _path = path ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DeskFlow", "user-settings.json");
    }

    public UserInterfaceSettings Load()
    {
        if (!File.Exists(_path))
            return new UserInterfaceSettings();

        try
        {
            using var stream = File.OpenRead(_path);
            var settings = JsonSerializer.Deserialize<UserInterfaceSettings>(stream, Options)
                           ?? new UserInterfaceSettings();
            return settings with
            {
                LanguageCode = NormalizeLanguageCode(settings.LanguageCode),
                TaskDetailsPanelWidth = NormalizeTaskDetailsPanelWidth(settings.TaskDetailsPanelWidth)
            };
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            return new UserInterfaceSettings();
        }
    }

    public void Save(UserInterfaceSettings settings)
    {
        var directory = Path.GetDirectoryName(_path)
                        ?? throw new InvalidOperationException("설정 저장 폴더를 확인할 수 없습니다.");
        Directory.CreateDirectory(directory);
        var temporaryPath = _path + ".tmp";

        try
        {
            using (var stream = File.Create(temporaryPath))
                JsonSerializer.Serialize(stream,
                    settings with
                    {
                        LanguageCode = NormalizeLanguageCode(settings.LanguageCode),
                        TaskDetailsPanelWidth = NormalizeTaskDetailsPanelWidth(settings.TaskDetailsPanelWidth)
                    }, Options);

            File.Move(temporaryPath, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static string NormalizeLanguageCode(string? languageCode)
        => string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ko";

    private static double NormalizeTaskDetailsPanelWidth(double width)
    {
        if (!double.IsFinite(width))
            return UserInterfaceSettings.DefaultTaskDetailsPanelWidth;

        return Math.Clamp(width,
            UserInterfaceSettings.MinimumTaskDetailsPanelWidth,
            UserInterfaceSettings.MaximumTaskDetailsPanelWidth);
    }
}
