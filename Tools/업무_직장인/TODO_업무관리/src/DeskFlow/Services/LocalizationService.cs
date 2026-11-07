using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Text.RegularExpressions;
using DeskFlow.Models;

namespace DeskFlow.Services;

public sealed class LocalizationService : INotifyPropertyChanged
{
    private static readonly ResourceManager Resources = new(
        "DeskFlow.Resources.Strings", Assembly.GetExecutingAssembly());

    public static LocalizationService Current { get; } = new();

    private string _languageCode = "ko";
    private CultureInfo _culture = CultureInfo.GetCultureInfo("ko-KR");

    public event PropertyChangedEventHandler? PropertyChanged;

    public string LanguageCode => _languageCode;

    public CultureInfo Culture => _culture;

    public string this[string key] => Resources.GetString(key, _culture) ?? key;

    public static string Get(string key) => Current[key];

    public static string GetText(string sourceText)
    {
        var key = CreateKey(sourceText);
        return Current[key] is { } value && value != key ? value : sourceText;
    }

    public static string GetErrorText(string sourceText)
    {
        var patterns = new (string Pattern, string ResourceKey)[]
        {
            (@"^데이터 파일을 읽는 중 문제가 발생했습니다\. 파일 위치: (.+)$", "Workspace_ReadFailure"),
            (@"^지원하지 않는 백업 버전입니다: (.+)$", "Transfer_UnsupportedVersion"),
            (@"^'(.+)' 업무의 기한이 시작일보다 빠릅니다\.$", "Transfer_TaskDueBeforeStart"),
            (@"^'(.+)' 업무의 기한 단계가 올바르지 않습니다\.$", "Transfer_TaskDeadlinePhasesInvalid"),
            (@"^'(.+)' 업무의 참조 항목이 올바르지 않습니다\.$", "Transfer_TaskReferencesInvalid"),
            (@"^'(.+)' 업무의 상위 업무를 찾을 수 없습니다\.$", "Transfer_ParentTaskMissing"),
            (@"^지원하지 않는 기존 상태 값입니다: (.+)$", "Status_UnsupportedLegacyValue")
        };

        foreach (var (pattern, resourceKey) in patterns)
        {
            var match = Regex.Match(sourceText, pattern, RegexOptions.Singleline);
            if (match.Success)
                return Format(resourceKey, match.Groups[1].Value);
        }

        return GetText(sourceText);
    }

    public static string FormatText(string sourceTemplate, params object?[] values)
        => string.Format(Current._culture, GetText(sourceTemplate), values);

    public static string Format(string resourceKey, params object?[] values)
        => string.Format(Current._culture, Current[resourceKey], values);

    public static string CreateKey(string sourceText)
    {
        var normalized = sourceText.Replace("＋", " Add ", StringComparison.Ordinal)
            .Replace("▾", " Down ", StringComparison.Ordinal);
        normalized = Regex.Replace(normalized, @"[^\p{L}\p{N}]+", "_").Trim('_');
        return $"L_{normalized}";
    }

    public static void ApplyLanguage(string? languageCode)
    {
        var normalized = string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ko";
        var languageChanged = Current._languageCode != normalized;
        Current._languageCode = normalized;
        Current._culture = CultureInfo.GetCultureInfo(normalized == "en" ? "en-US" : "ko-KR");
        CultureInfo.CurrentCulture = Current._culture;
        CultureInfo.CurrentUICulture = Current._culture;
        CultureInfo.DefaultThreadCurrentCulture = Current._culture;
        CultureInfo.DefaultThreadCurrentUICulture = Current._culture;
        if (!languageChanged)
            return;

        Current.PropertyChanged?.Invoke(Current, new PropertyChangedEventArgs(nameof(LanguageCode)));
        Current.PropertyChanged?.Invoke(Current, new PropertyChangedEventArgs("Item[]"));
    }

    public static string GetStatusDisplayName(TaskStatusDefinition status)
    {
        if (status.Id == WorkStatus.NotStarted && status.Name == "미착수")
            return Get("Status_NotStarted");
        if (status.Id == WorkStatus.InProgress && status.Name == "진행 중")
            return Get("Status_InProgress");
        if (status.Id == WorkStatus.Waiting && status.Name == "대기")
            return Get("Status_Waiting");
        if (status.Id == WorkStatus.Completed && status.Name == "완료")
            return Get("Status_Completed");

        return status.Name;
    }

    public static string GetWorkTypeDisplayName(string? workType) => workType switch
    {
        "업무" => Get("WorkType_Work"),
        "회의" => Get("WorkType_Meeting"),
        "문서작성" => Get("WorkType_DocumentWriting"),
        "검토" => Get("WorkType_Review"),
        "학습" => Get("WorkType_Learning"),
        "개인 프로젝트" => Get("WorkType_PersonalProject"),
        _ => workType ?? string.Empty
    };
}
