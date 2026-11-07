using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows.Media;
using DeskFlow.Models;

namespace DeskFlow.Services;

public static class WorkspaceTransferService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static void ExportJson(string path, WorkspaceData workspace) => WriteJsonAtomically(path, workspace);

    public static WorkspaceData ImportJson(string path)
    {
        using var stream = File.OpenRead(path);
        var workspace = JsonSerializer.Deserialize<WorkspaceData>(stream, JsonOptions)
                        ?? throw new InvalidDataException("백업 파일에 업무 데이터가 없습니다.");
        Validate(workspace);
        workspace.BindStatusDefinitions();
        return workspace;
    }

    public static void ExportCsv(string path, WorkspaceData workspace)
    {
        workspace.BindStatusDefinitions();
        var fullPath = Path.GetFullPath(path);
        var temporaryPath = fullPath + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        try
        {
            using (var writer = new StreamWriter(temporaryPath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)))
            {
                var header = new[] { "Id", "ParentId", "Title", "Detail", "Status", "Type", "StartDate", "DueDate", "Labels", "DeadlinePhases", "References", "ModifiedAt", "CompletedAt" };
                writer.WriteLine(string.Join(',', header.Select(EscapeCsv)));

                foreach (var item in workspace.WorkItems.OrderBy(item => item.DueDate ?? DateTime.MaxValue)
                             .ThenBy(item => item.Title, StringComparer.CurrentCultureIgnoreCase))
                {
                    var fields = new[]
                    {
                        item.Id.ToString(), item.ParentId?.ToString() ?? string.Empty, item.Title, item.Detail,
                item.StatusLabel, item.Type, FormatDate(item.StartDate), FormatDate(item.DueDate),
                string.Join("; ", item.Labels),
                JsonSerializer.Serialize(item.DeadlinePhases, JsonOptions),
                JsonSerializer.Serialize(item.References, JsonOptions),
                item.ModifiedAt.ToString("O", CultureInfo.InvariantCulture),
                item.CompletedAt?.ToString("O", CultureInfo.InvariantCulture) ?? string.Empty
                    };
                    writer.WriteLine(string.Join(',', fields.Select(EscapeCsv)));
                }
            }
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static void WriteJsonAtomically(string path, WorkspaceData workspace)
    {
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)
                        ?? throw new InvalidOperationException("저장 폴더를 확인할 수 없습니다.");
        Directory.CreateDirectory(directory);
        var temporaryPath = fullPath + ".tmp";
        try
        {
            using (var stream = File.Create(temporaryPath))
                JsonSerializer.Serialize(stream, workspace, JsonOptions);
            File.Move(temporaryPath, fullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }

    private static void Validate(WorkspaceData workspace)
    {
        if (workspace.SchemaVersion != 1)
            throw new InvalidDataException($"지원하지 않는 백업 버전입니다: {workspace.SchemaVersion}");
        if (workspace.WorkItems is null || workspace.WorkTypes is null || workspace.Labels is null || workspace.ViewTabs is null)
            throw new InvalidDataException("백업의 필수 목록이 비어 있거나 손상되었습니다.");

        if (workspace.Statuses is null || workspace.Statuses.Count == 0)
            throw new InvalidDataException("백업에 업무 상태 정의가 없습니다.");

        var statusIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var statusNames = new HashSet<string>(StringComparer.CurrentCultureIgnoreCase);
        foreach (var status in workspace.Statuses)
        {
            if (status is null || string.IsNullOrWhiteSpace(status.Id) || status.Id != status.Id.Trim()
                || !statusIds.Add(status.Id) || string.IsNullOrWhiteSpace(status.Name)
                || !statusNames.Add(status.Name) || !IsValidStatusColor(status.Color))
                throw new InvalidDataException("업무 상태 정의에 비어 있거나 중복된 ID·이름 또는 잘못된 색상이 있습니다.");
        }

        if (!workspace.Statuses.Any(status => status.IsCompleted))
            throw new InvalidDataException("완료로 처리되는 업무 상태가 최소 하나 필요합니다.");

        var taskIds = new HashSet<Guid>();
        foreach (var item in workspace.WorkItems)
        {
            if (item is null || item.Id == Guid.Empty || !taskIds.Add(item.Id) || string.IsNullOrWhiteSpace(item.Title)
                || string.IsNullOrWhiteSpace(item.Type) || !statusIds.Contains(item.Status)
                || item.Labels is null || item.DeadlinePhases is null || item.References is null)
                throw new InvalidDataException("업무 항목에 필수 값이 없거나 ID가 중복되었습니다.");
            if (item.StartDate is DateTime start && item.DueDate is DateTime due && due.Date < start.Date)
                throw new InvalidDataException($"'{item.Title}' 업무의 기한이 시작일보다 빠릅니다.");
            if (item.DeadlinePhases.Any(phase => phase is null || string.IsNullOrWhiteSpace(phase.Name) || phase.EndDate.Date < phase.StartDate.Date))
                throw new InvalidDataException($"'{item.Title}' 업무의 기한 단계가 올바르지 않습니다.");
            if (item.References.Any(reference => reference is null || !Enum.IsDefined(reference.Kind)
                || string.IsNullOrWhiteSpace(reference.Location)))
                throw new InvalidDataException($"'{item.Title}' 업무의 참조 항목이 올바르지 않습니다.");
        }

        var byId = workspace.WorkItems.ToDictionary(item => item.Id);
        foreach (var item in workspace.WorkItems)
        {
            if (item.ParentId is Guid parentId && (!byId.ContainsKey(parentId) || parentId == item.Id))
                throw new InvalidDataException($"'{item.Title}' 업무의 상위 업무를 찾을 수 없습니다.");
            var visited = new HashSet<Guid>();
            var current = item;
            while (current.ParentId is Guid ancestorId)
            {
                if (!visited.Add(current.Id) || !byId.TryGetValue(ancestorId, out var parent))
                    throw new InvalidDataException("상위 업무 연결에 순환 참조가 있습니다.");
                current = parent;
            }
        }

        if (workspace.WorkTypes.Count == 0 || workspace.WorkTypes.Any(string.IsNullOrWhiteSpace)
            || workspace.WorkTypes.Distinct(StringComparer.CurrentCultureIgnoreCase).Count() != workspace.WorkTypes.Count)
            throw new InvalidDataException("업무 유형 목록이 비어 있거나 중복되었습니다.");
        if (workspace.Labels.Any(label => label is null || string.IsNullOrWhiteSpace(label.Name))
            || workspace.Labels.Select(label => label.Name).Distinct(StringComparer.CurrentCultureIgnoreCase).Count() != workspace.Labels.Count)
            throw new InvalidDataException("라벨 목록에 비어 있거나 중복된 이름이 있습니다.");
        if (workspace.ViewTabs.Any(tab => tab is null || string.IsNullOrWhiteSpace(tab.Name) || !Enum.IsDefined(tab.Kind)
            || tab.StatusFilter is not null && !statusIds.Contains(tab.StatusFilter)))
            throw new InvalidDataException("사용자 보기 탭 정보가 올바르지 않습니다.");
    }

    private static bool IsValidStatusColor(string? color) => color is { Length: 7 } && color[0] == '#'
        && color.AsSpan(1).ToString().All(Uri.IsHexDigit);

    private static string FormatDate(DateTime? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty;

    private static string EscapeCsv(string? value)
    {
        value ??= string.Empty;
        var trimmed = value.TrimStart();
        var safeValue = trimmed.Length > 0 && trimmed[0] is '=' or '+' or '-' or '@' ? "'" + value : value;
        return $"\"{safeValue.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
