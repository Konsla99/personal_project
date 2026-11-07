using System.IO;
using System.Text.Json;
using DeskFlow.Models;

namespace DeskFlow.Services;

public sealed class JsonWorkspaceStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _path;

    public JsonWorkspaceStore(string? path = null)
    {
        _path = path ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DeskFlow", "workspace.json");
    }

    public WorkspaceData Load()
    {
        if (!File.Exists(_path))
            return new WorkspaceData();

        try
        {
            using var stream = File.OpenRead(_path);
            return JsonSerializer.Deserialize<WorkspaceData>(stream, Options)
                   ?? throw new InvalidDataException("업무 데이터가 비어 있습니다.");
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            throw new InvalidDataException($"데이터 파일을 읽는 중 문제가 발생했습니다. 파일 위치: {_path}", ex);
        }
    }

    public void Save(WorkspaceData workspace)
    {
        var directory = Path.GetDirectoryName(_path)
                        ?? throw new InvalidOperationException("데이터 저장 폴더를 확인할 수 없습니다.");
        Directory.CreateDirectory(directory);
        var temporaryPath = _path + ".tmp";

        try
        {
            using (var stream = File.Create(temporaryPath))
                JsonSerializer.Serialize(stream, workspace, Options);

            File.Move(temporaryPath, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }
}
