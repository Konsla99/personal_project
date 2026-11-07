using System.Text.Json;
using System.Text.Json.Serialization;
using DeskFlow.Models;

namespace DeskFlow.Services;

public sealed class StatusIdJsonConverter : JsonConverter<string?>
{
    public override bool HandleNull => true;

    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        if (reader.TokenType == JsonTokenType.String)
        {
            var value = reader.GetString();
            return string.IsNullOrWhiteSpace(value)
                ? throw new JsonException("상태 ID가 비어 있습니다.")
                : value;
        }

        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var legacyStatus))
        {
            return legacyStatus switch
            {
                0 => WorkStatus.NotStarted,
                1 => WorkStatus.InProgress,
                2 => WorkStatus.Waiting,
                3 => WorkStatus.Completed,
                _ => throw new JsonException($"지원하지 않는 기존 상태 값입니다: {legacyStatus}")
            };
        }

        throw new JsonException("상태는 기존 숫자 0~3 또는 상태 ID 문자열이어야 합니다.");
    }

    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value is null)
            writer.WriteNullValue();
        else
            writer.WriteStringValue(value);
    }
}
