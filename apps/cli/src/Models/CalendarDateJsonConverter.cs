using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BitFinance.Cli.Models;

/// <summary>
/// Reads calendar dates sent either as "yyyy-MM-dd" or as a timestamp ("yyyy-MM-ddTHH:mm:ss..."),
/// keeping the date exactly as written instead of shifting it through a time zone. Writes "yyyy-MM-dd".
/// </summary>
public sealed class CalendarDateJsonConverter : JsonConverter<DateOnly>
{
    public const string Format = "yyyy-MM-dd";

    public override DateOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        if (value is null || value.Length < Format.Length ||
            !DateOnly.TryParseExact(value[..Format.Length], Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new JsonException($"Invalid calendar date: '{value}'.");
        }

        return date;
    }

    public override void Write(Utf8JsonWriter writer, DateOnly value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
}
