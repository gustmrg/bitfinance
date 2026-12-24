using BitFinance.Business.Enums;

namespace BitFinance.Business.Entities;

/// <summary>
/// Represents an organization (tenant) in the system. All bills and expenses are scoped to an organization.
/// </summary>
public class Organization
{
    private const string DefaultTimeZoneId = "America/Sao_Paulo";

    /// <summary>
    /// Unique identifier for the organization.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// The display name of the organization.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// The date and time when this organization was created.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// The date and time when this organization was last updated.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// The IANA time zone identifier used for date/time calculations (e.g., "America/Sao_Paulo").
    /// </summary>
    public string TimeZoneId { get; set; } = "America/Sao_Paulo";

    /// <summary>
    /// The currency of every amount in this organization. Changing it relabels amounts; nothing is converted.
    /// </summary>
    public Currency Currency { get; set; } = Currency.BRL;

    /// <summary>
    /// The subscription plan tier for this organization. Determines feature access and resource limits.
    /// </summary>
    public PlanTier PlanTier { get; set; } = PlanTier.Free;

    /// <summary>
    /// The UTC date and time when the current plan tier expires.
    /// After expiration, <see cref="EffectivePlanTier"/> returns <see cref="PlanTier.Free"/>.
    /// For lifetime plans, set to a far-future date. Always non-null to prevent accidental lifetime access.
    /// </summary>
    public DateTime PlanExpiresAt { get; set; } = DateTime.UtcNow.AddMonths(1);

    /// <summary>
    /// Returns the effective plan tier, accounting for expiration.
    /// If <see cref="PlanExpiresAt"/> is in the past, returns <see cref="PlanTier.Free"/>.
    /// </summary>
    public PlanTier EffectivePlanTier =>
        PlanExpiresAt < DateTime.UtcNow ? PlanTier.Free : PlanTier;

    /// <summary>
    /// The members of this organization, including their roles.
    /// </summary>
    public ICollection<OrganizationMember> Members { get; set; } = new List<OrganizationMember>();

    /// <summary>
    /// Pending and historical invitations for this organization.
    /// </summary>
    public ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();

    /// <summary>
    /// Optional monthly budget configured for this organization.
    /// </summary>
    public Budget? Budget { get; set; }

    /// <summary>
    /// The bills associated with this organization.
    /// </summary>
    public ICollection<Bill> Bills { get; set; } = new List<Bill>();

    /// <summary>
    /// The expenses recorded for this organization.
    /// </summary>
    public ICollection<Expense> Expenses { get; set; } = new List<Expense>();

    /// <summary>
    /// Returns the current date in the organization's configured time zone.
    /// </summary>
    /// <returns>The current local <see cref="DateOnly"/> for this organization.</returns>
    public DateOnly GetCurrentLocalDate()
    {
        return GetLocalDate(DateTime.UtcNow);
    }

    /// <summary>
    /// Returns the calendar date represented by a timestamp in the organization's time zone.
    /// Date-only values, represented by an unspecified <see cref="DateTime"/>, are preserved.
    /// </summary>
    public DateOnly GetLocalDate(DateTime dateTime)
    {
        if (dateTime.Kind == DateTimeKind.Unspecified)
            return DateOnly.FromDateTime(dateTime);

        var utcDateTime = dateTime.Kind == DateTimeKind.Utc
            ? dateTime
            : dateTime.ToUniversalTime();
        var localDateTime = TimeZoneInfo.ConvertTimeFromUtc(utcDateTime, ResolveTimeZone(TimeZoneId));

        return DateOnly.FromDateTime(localDateTime);
    }

    /// <summary>
    /// Returns the UTC instant represented by a timestamp.
    /// Unspecified values are read as wall-clock time in the organization's time zone.
    /// </summary>
    public DateTime GetUtcDateTime(DateTime dateTime)
    {
        if (dateTime.Kind != DateTimeKind.Unspecified)
            return dateTime.ToUniversalTime();

        var timeZone = ResolveTimeZone(TimeZoneId);

        // ConvertTimeToUtc throws for local times skipped by a daylight saving change.
        // The offset in force before the change moves them past the gap.
        if (timeZone.IsInvalidTime(dateTime))
            return DateTime.SpecifyKind(dateTime - timeZone.GetUtcOffset(dateTime), DateTimeKind.Utc);

        return TimeZoneInfo.ConvertTimeToUtc(dateTime, timeZone);
    }

    /// <summary>
    /// Returns the UTC start (inclusive) and end (exclusive) of the current month in the organization's time zone.
    /// </summary>
    public (DateTime StartUtc, DateTime EndUtc) GetCurrentMonthBoundariesUtc()
    {
        var timeZone = ResolveTimeZone(TimeZoneId);
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone);
        var monthStart = new DateTime(localNow.Year, localNow.Month, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var monthEnd = monthStart.AddMonths(1);

        var startUtc = TimeZoneInfo.ConvertTimeToUtc(monthStart, timeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(monthEnd, timeZone);

        return (startUtc, endUtc);
    }

    private static TimeZoneInfo ResolveTimeZone(string? timeZoneId)
    {
        foreach (var candidate in GetTimeZoneCandidates(timeZoneId))
        {
            if (TryResolveTimeZone(candidate, out var resolvedTimeZone))
            {
                return resolvedTimeZone;
            }
        }

        return TimeZoneInfo.Utc;
    }

    private static bool TryResolveTimeZone(string timeZoneId, out TimeZoneInfo resolvedTimeZone)
    {
        try
        {
            resolvedTimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            resolvedTimeZone = TimeZoneInfo.Utc;
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            resolvedTimeZone = TimeZoneInfo.Utc;
            return false;
        }
    }

    private static IEnumerable<string> GetTimeZoneCandidates(string? timeZoneId)
    {
        var normalizedTimeZoneId = NormalizeTimeZoneId(timeZoneId);

        if (!string.IsNullOrWhiteSpace(normalizedTimeZoneId))
            yield return normalizedTimeZoneId;

        if (!string.Equals(normalizedTimeZoneId, DefaultTimeZoneId, StringComparison.Ordinal))
            yield return DefaultTimeZoneId;

        if (!string.Equals(normalizedTimeZoneId, "UTC", StringComparison.OrdinalIgnoreCase))
            yield return "UTC";
    }

    private static string NormalizeTimeZoneId(string? timeZoneId)
    {
        return string.IsNullOrWhiteSpace(timeZoneId)
            ? string.Empty
            : timeZoneId.Trim().Replace(' ', '_');
    }
}
