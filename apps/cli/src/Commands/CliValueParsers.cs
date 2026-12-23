using BitFinance.Cli.Errors;
using BitFinance.Cli.Models;
using System.Globalization;

namespace BitFinance.Cli.Commands;

internal static class CliValueParsers
{
    public static DateOnly ParseCalendarDate(string value, string optionName) =>
        DateOnly.TryParseExact(value, CalendarDateJsonConverter.Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : throw CliException.InvalidArguments($"{optionName} must be a calendar date in yyyy-MM-dd format.");

    public static DateTimeOffset ParseRequiredDate(string value, string optionName) =>
        ParseOptionalDate(value, optionName)
        ?? throw CliException.InvalidArguments($"{optionName} is required.");

    public static DateTimeOffset? ParseOptionalDate(string? value, string optionName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        // RoundtripKind leaves a value without an offset as Unspecified. The machine's time zone would decide its day.
        if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dateTime)
            || dateTime.Kind == DateTimeKind.Unspecified
            || !DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            throw CliException.InvalidArguments($"{optionName} must be an ISO 8601 date and time with an offset, such as 2026-08-20T12:00:00-03:00.");
        }

        return parsed;
    }

    public static void ValidateDateRange(DateTimeOffset? from, DateTimeOffset? to)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            throw CliException.InvalidArguments("--from must be earlier than or equal to --to.");
        }
    }

    public static decimal ParseRequiredDecimal(string value, string optionName) =>
        ParseOptionalDecimal(value, optionName)
        ?? throw CliException.InvalidArguments($"{optionName} is required.");

    public static decimal? ParseOptionalDecimal(string? value, string optionName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
        {
            throw CliException.InvalidArguments($"{optionName} must be a decimal number using invariant formatting.");
        }

        return parsed;
    }

    public static void ValidateNotes(string? notes)
    {
        if (notes?.Length > 2000)
        {
            throw CliException.InvalidArguments("--notes must be 2,000 characters or fewer.");
        }
    }
}
