using System.Text.Json;
using System.Text.Json.Serialization;

namespace BitFinance.MCP.Models;

public sealed record CurrentApiKeyResponse(Guid Id, string Name, DateTimeOffset? ExpiresAt, List<ApiKeyOrganizationResponse> Organizations);

public sealed record ApiKeyOrganizationResponse(Guid OrganizationId, string Name, string Access, string Currency);

public sealed class OrganizationDetailsResponse
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public OrganizationBudgetResponse? Budget { get; init; }
    public string PlanTier { get; init; } = string.Empty;
    public string Currency { get; init; } = string.Empty;
    public DateTimeOffset PlanExpiresAt { get; init; }
    public List<OrganizationMemberResponse> Members { get; init; } = [];
}

public sealed record OrganizationMemberResponse(string Id, string UserName, string Email, string Role, DateTimeOffset JoinedAt);

public sealed record OrganizationBudgetResponse(Guid Id, decimal Amount, DateTimeOffset CreatedAt, DateTimeOffset? UpdatedAt);

public class PagedResponse<T>
{
    public List<T> Data { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalRecords { get; init; }
    public int TotalPages { get; init; }
}

public sealed class AttachmentResponse
{
    public Guid Id { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public string FileCategory { get; init; } = string.Empty;
    public string AttachmentType { get; init; } = string.Empty;
}

public sealed class BillResponse
{
    public Guid Id { get; init; }
    public string Description { get; init; } = string.Empty;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? Notes { get; init; }
    public string Category { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public decimal AmountDue { get; init; }
    public decimal? AmountPaid { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? CreatedDate { get; init; }
    [JsonConverter(typeof(CalendarDateJsonConverter))]
    public DateOnly? DueDate { get; init; }
    public DateTimeOffset? PaymentDate { get; init; }
    public DateTimeOffset? PaidDate { get; init; }
    public Guid? BillSeriesId { get; init; }
    public int? OccurrenceNumber { get; init; }
    public int? TotalOccurrences { get; init; }
    public string? BillSeriesType { get; init; }
    public string? BillSeriesFrequency { get; init; }
    public bool? BillSeriesIsActive { get; init; }
    public List<AttachmentResponse> Attachments { get; init; } = [];
}

public sealed class ExpenseResponse
{
    public Guid Id { get; init; }
    public string Description { get; init; } = string.Empty;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? Notes { get; init; }
    public string Category { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? PaymentMethod { get; init; }
    public decimal Amount { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public List<AttachmentResponse> Attachments { get; init; } = [];
}

public sealed class BillPageResponse : PagedResponse<BillResponse>
{
    public BillSummaryResponse Summary { get; init; } = new();
}

public sealed class BillSummaryResponse
{
    public decimal ToPay { get; init; }
    public decimal Overdue { get; init; }
    public decimal NextSevenDays { get; init; }
    public decimal Paid { get; init; }
}

public sealed class BillSeriesResponse
{
    public Guid Id { get; init; }
    public string Description { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Frequency { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public decimal AmountDue { get; init; }
    [JsonConverter(typeof(CalendarDateJsonConverter))]
    public DateOnly StartDate { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int? TotalOccurrences { get; init; }
    public int GeneratedOccurrences { get; init; }
    public bool IsActive { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public DateTimeOffset? StoppedAt { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public Guid? NextBillId { get; init; }
    [JsonConverter(typeof(CalendarDateJsonConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public DateOnly? NextDueDate { get; init; }
}

public sealed class DashboardSummaryResponse
{
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public decimal? MonthlyBudget { get; init; }
    public decimal SpentThisMonth { get; init; }
    public decimal SpentOnBills { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public decimal? RemainingBudget { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int? SpentPercentage { get; init; }
    public decimal UpcomingBillsAmount { get; init; }
    public int UpcomingBillsCount { get; init; }
}

public sealed class ReportResponse
{
    [JsonConverter(typeof(CalendarDateJsonConverter))]
    public DateOnly From { get; init; }
    [JsonConverter(typeof(CalendarDateJsonConverter))]
    public DateOnly To { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public decimal? MonthlyBudget { get; init; }
    public List<MonthlyReportItem> Months { get; init; } = [];
    public List<CategoryReportItem> ExpenseCategories { get; init; } = [];
    public List<CategoryReportItem> BillCategories { get; init; } = [];
}

public sealed record MonthlyReportItem(
    int Year,
    int Month,
    decimal ExpensesTotal,
    decimal BillsTotal,
    decimal BillsPaidTotal);

public sealed record CategoryReportItem(string Category, decimal Total, int Count);

public sealed class BudgetResponse
{
    public Guid Id { get; init; }
    public Guid OrganizationId { get; init; }
    public decimal Amount { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public DateTimeOffset? UpdatedAt { get; init; }
}

public sealed class BudgetStatusResponse
{
    public bool Configured { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public BudgetResponse? Budget { get; init; }
}

public sealed record UpsertBudgetRequest(decimal Amount);

public sealed class ExpensePageResponse : PagedResponse<ExpenseResponse>
{
    public ExpenseSummaryResponse Summary { get; init; } = new();
}

public sealed class ExpenseSummaryResponse
{
    public decimal TotalAmount { get; init; }
    public decimal AverageAmount { get; init; }
}

public sealed class UpcomingBillsResponse
{
    public List<DashboardBillResponse> Data { get; init; } = [];
}

public sealed class RecentExpensesResponse
{
    public List<DashboardExpenseResponse> Data { get; init; } = [];
}

public sealed class DashboardBillResponse
{
    public Guid Id { get; init; }
    public string Description { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public decimal AmountDue { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    [JsonConverter(typeof(CalendarDateJsonConverter))]
    public DateOnly DueDate { get; init; }
}

public sealed class DashboardExpenseResponse
{
    public Guid Id { get; init; }
    public string Description { get; init; } = string.Empty;
    public string Category { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public DateTimeOffset Date { get; init; }
}

[JsonConverter(typeof(JsonStringEnumConverter<BillFrequency>))]
public enum BillFrequency
{
    Daily,
    Weekly,
    Monthly,
    Annually
}

public sealed record CreateBillRequest(
    string Description,
    string Category,
    string Status,
    [property: JsonConverter(typeof(CalendarDateJsonConverter))] DateOnly DueDate,
    DateTimeOffset? PaymentDate,
    decimal AmountDue,
    decimal? AmountPaid,
    BillFrequency? Frequency = null,
    int? Installments = null,
    string? Notes = null);

public sealed record UpdateBillRequest(
    string Description,
    string Category,
    string Status,
    [property: JsonConverter(typeof(CalendarDateJsonConverter))] DateOnly DueDate,
    DateTimeOffset? PaymentDate,
    decimal AmountDue,
    decimal? AmountPaid,
    string? Notes = null);

public sealed class UpdateBillResponse
{
    public Guid Id { get; init; }
    public string Description { get; init; } = string.Empty;
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? Notes { get; init; }
    public string Category { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public decimal AmountDue { get; init; }
    public decimal? AmountPaid { get; init; }
    [JsonConverter(typeof(CalendarDateJsonConverter))]
    public DateOnly DueDate { get; init; }
    public DateTimeOffset? PaidDate { get; init; }
    public Guid? BillSeriesId { get; init; }
    public int? OccurrenceNumber { get; init; }
    public int? TotalOccurrences { get; init; }
    public string? BillSeriesType { get; init; }
    public bool? BillSeriesIsActive { get; init; }
}

public sealed class UploadDocumentResponse
{
    public Guid Id { get; init; }
    public string FileName { get; init; } = string.Empty;
    public string ContentType { get; init; } = string.Empty;
    public string FileCategory { get; init; } = string.Empty;
    public string AttachmentType { get; init; } = string.Empty;
}

public sealed record DocumentDownloadUrlResponse(
    string Url,
    string FileName,
    string ContentType,
    DateTimeOffset ExpiresAt);

public sealed record DeleteBillResponse(bool Deleted, Guid BillId);

public sealed record StopBillSeriesResponse(bool Stopped, Guid SeriesId);

public sealed record DeleteBillDocumentResponse(bool Deleted, Guid DocumentId);

public sealed record DeleteExpenseDocumentResponse(bool Deleted, Guid DocumentId);

public sealed record CreateExpenseRequest(
    string Description,
    string Category,
    decimal Amount,
    string Status,
    DateTimeOffset? OccurredAt,
    string? Notes = null,
    string? PaymentMethod = null);

public sealed record CreateExpenseBatchItemRequest(
    string Description,
    string Category,
    decimal Amount,
    string Status,
    DateTimeOffset? OccurredAt = null,
    string? Notes = null,
    string? PaymentMethod = null);

public sealed record CreateExpensesBatchRequest(
    IReadOnlyList<CreateExpenseBatchItemRequest> Items);

public sealed record CreateExpensesBatchResponse(IReadOnlyList<ExpenseResponse> Data);

public sealed record UpdateExpenseRequest(
    string Description,
    string Category,
    decimal Amount,
    string Status,
    DateTimeOffset? OccurredAt,
    string? Notes = null,
    string? PaymentMethod = null);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, Converters = [typeof(UtcDateTimeOffsetJsonConverter)])]
[JsonSerializable(typeof(CurrentApiKeyResponse))]
[JsonSerializable(typeof(List<ApiKeyOrganizationResponse>))]
[JsonSerializable(typeof(OrganizationDetailsResponse))]
[JsonSerializable(typeof(PagedResponse<BillResponse>))]
[JsonSerializable(typeof(BillPageResponse))]
[JsonSerializable(typeof(BillSummaryResponse))]
[JsonSerializable(typeof(BillSeriesResponse))]
[JsonSerializable(typeof(List<BillSeriesResponse>))]
[JsonSerializable(typeof(DashboardSummaryResponse))]
[JsonSerializable(typeof(ReportResponse))]
[JsonSerializable(typeof(MonthlyReportItem))]
[JsonSerializable(typeof(CategoryReportItem))]
[JsonSerializable(typeof(BudgetResponse))]
[JsonSerializable(typeof(BudgetStatusResponse))]
[JsonSerializable(typeof(UpsertBudgetRequest))]
[JsonSerializable(typeof(PagedResponse<ExpenseResponse>))]
[JsonSerializable(typeof(ExpensePageResponse))]
[JsonSerializable(typeof(BillResponse))]
[JsonSerializable(typeof(ExpenseResponse))]
[JsonSerializable(typeof(UpcomingBillsResponse))]
[JsonSerializable(typeof(RecentExpensesResponse))]
[JsonSerializable(typeof(BillFrequency))]
[JsonSerializable(typeof(CreateBillRequest))]
[JsonSerializable(typeof(UpdateBillRequest))]
[JsonSerializable(typeof(UpdateBillResponse))]
[JsonSerializable(typeof(UploadDocumentResponse))]
[JsonSerializable(typeof(DocumentDownloadUrlResponse))]
[JsonSerializable(typeof(CreateExpenseRequest))]
[JsonSerializable(typeof(CreateExpenseBatchItemRequest))]
[JsonSerializable(typeof(CreateExpensesBatchRequest))]
[JsonSerializable(typeof(CreateExpensesBatchResponse))]
[JsonSerializable(typeof(UpdateExpenseRequest))]
public partial class BitFinanceJsonContext : JsonSerializerContext;
