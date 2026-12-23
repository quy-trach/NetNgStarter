using System.Text.Json;
using System.Text.Json.Serialization;

namespace NetNgStarter.Api.Common.Serialization;

/// <summary>
/// Ensures all DateTime values are serialized as ISO-8601 with trailing 'Z' (UTC designator).
/// Prevents client browsers from misinterpreting UTC timestamps as local time.
/// </summary>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    private const string IsoUtcFormat = "yyyy-MM-ddTHH:mm:ssZ";

    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var dateTime = reader.GetDateTime();
        return DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        var utc = value.Kind switch
        {
            DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => value
        };

        writer.WriteStringValue(utc.ToString(IsoUtcFormat));
    }
}

/// <summary>
/// Ensures all nullable DateTime? values are serialized as ISO-8601 with trailing 'Z' (UTC designator).
/// </summary>
public sealed class NullableUtcDateTimeJsonConverter : JsonConverter<DateTime?>
{
    private const string IsoUtcFormat = "yyyy-MM-ddTHH:mm:ssZ";

    public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        var dateTime = reader.GetDateTime();
        return DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
    }

    public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
    {
        if (!value.HasValue)
        {
            writer.WriteNullValue();
            return;
        }

        var val = value.Value;
        var utc = val.Kind switch
        {
            DateTimeKind.Unspecified => DateTime.SpecifyKind(val, DateTimeKind.Utc),
            DateTimeKind.Local => val.ToUniversalTime(),
            _ => val
        };

        writer.WriteStringValue(utc.ToString(IsoUtcFormat));
    }
}
