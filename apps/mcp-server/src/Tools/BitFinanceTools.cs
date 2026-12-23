using System.ComponentModel;
using BitFinance.MCP.Models;
using BitFinance.MCP.Services;
using ModelContextProtocol.Server;

namespace BitFinance.MCP.Tools;

[McpServerToolType]
public sealed class BitFinanceTools
{
    private const string BillCategories = "Housing, Transportation, Food, Utilities, Clothing, Healthcare, Insurance, Personal, Debt, Savings, Education, Entertainment, Miscellaneous, Subscriptions, Taxes, Pets";
    private const string BillStatuses = "Created, Due, Paid, Overdue, Cancelled, Upcoming";
    private const string BillFrequencies = "Daily, Weekly, Monthly, Annually";
    private const string BillTypes = "OneTime, Recurring, Installment";
    private const string ExpenseCategories = "Housing, Transportation, Food, Utilities, Clothing, Healthcare, Insurance, Personal, Debt, Savings, Education, Entertainment, Travel, Pets, Gifts, Miscellaneous, Subscriptions, Taxes";
    private const string ExpenseStatuses = "Pending, Paid, Cancelled";
    private const string PaymentMethods = "Cash, CreditCard, DebitCard, Pix, BankTransfer, Boleto, Other";
    private const string FileCategories = "Boleto, Receipt, Invoice, Other";

    private readonly IBitFinanceApiClient _apiClient;

    public BitFinanceTools(IBitFinanceApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [McpServerTool]
    [Description("Lists the organizations this agent's API key can access, with the access level in each: Read (read only) or ReadWrite (can also create, update and delete). Writes to a Read organization fail with 403. Also returns each organization's ISO 4217 currency; every amount in an organization is in that currency.")]
    public Task<List<ApiKeyOrganizationResponse>> bitfinance_list_organizations(CancellationToken cancellationToken = default)
    {
        return _apiClient.ListOrganizationsAsync(cancellationToken);
    }

    [McpServerTool]
    [Description("Gets organization details and members, including the ISO 4217 currency that all of its amounts are in. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<OrganizationDetailsResponse> bitfinance_get_organization(
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.GetOrganizationAsync(organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Gets the configured monthly budget for an organization. Returns configured=false and budget=null when no monthly budget has been set yet. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<BudgetStatusResponse> bitfinance_get_budget(
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.GetBudgetAsync(organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Creates or updates the organization's monthly budget amount. Requires ReadWrite API key access and an Owner or Admin role in the organization. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<BudgetResponse> bitfinance_upsert_budget(
        [Description("Monthly budget amount. Must be greater than or equal to zero.")] decimal amount,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.UpsertBudgetAsync(amount, organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Gets aggregate dashboard metrics for the organization: monthly budget, total spent (expenses + paid bills), paid bills total, remaining budget, budget percentage used, and upcoming bills count/total. Defaults to the current month in the organization's time zone when from and to are omitted. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<DashboardSummaryResponse> bitfinance_get_dashboard_summary(
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Optional start date/time filter as ISO 8601.")] DateTimeOffset? from = null,
        [Description("Optional end date/time filter as ISO 8601.")] DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.GetDashboardSummaryAsync(organizationId, from, to, cancellationToken);
    }

    [McpServerTool]
    [Description("Gets upcoming bills for the organization dashboard. Defaults to the current month in the organization's time zone when from and to are omitted. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<UpcomingBillsResponse> bitfinance_get_upcoming_bills(
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Optional start date/time filter as ISO 8601.")] DateTimeOffset? from = null,
        [Description("Optional end date/time filter as ISO 8601.")] DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.GetUpcomingBillsAsync(organizationId, from, to, cancellationToken);
    }

    [McpServerTool]
    [Description("Gets recent expenses for the organization dashboard. Defaults to the current month in the organization's time zone when from and to are omitted. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<RecentExpensesResponse> bitfinance_get_recent_expenses(
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Optional start date/time filter as ISO 8601.")] DateTimeOffset? from = null,
        [Description("Optional end date/time filter as ISO 8601.")] DateTimeOffset? to = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.GetRecentExpensesAsync(organizationId, from, to, cancellationToken);
    }

    [McpServerTool]
    [Description("Gets a multi-month spending report with monthly totals (expenses, bills due, bills paid), configured monthly budget, and category breakdowns for both expenses and bills over the last N months (including the current month). When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<ReportResponse> bitfinance_get_spending_report(
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Number of months to include, from 1 to 24. Default is 6.")] int months = 6,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.GetSpendingReportAsync(organizationId, months, cancellationToken);
    }

    [McpServerTool]
    [Description("Lists bills for an organization with optional paging, date, status, description, and type filtering, plus summary totals across all matching bills (toPay, overdue, nextSevenDays, paid). Valid types: " + BillTypes + ". When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<BillPageResponse> bitfinance_list_bills(
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Page number, starting at 1.")] int page = 1,
        [Description("Page size. Default is 100.")] int pageSize = 100,
        [Description("Optional start date/time filter as ISO 8601.")] DateTimeOffset? from = null,
        [Description("Optional end date/time filter as ISO 8601.")] DateTimeOffset? to = null,
        [Description("Optional comma-separated statuses to filter by (created, due, paid, overdue, cancelled, upcoming).")] string? status = null,
        [Description("Optional description search text (case-insensitive contains).")] string? description = null,
        [Description("Optional bill type filter. Valid values: " + BillTypes + ".")] string? type = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.ListBillsAsync(organizationId, page, pageSize, from, to, status, description, type, cancellationToken);
    }

    [McpServerTool]
    [Description("Lists recurring and installment bill series for an organization, including schedule, active status, generated occurrences, and the next open bill occurrence for each series. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<List<BillSeriesResponse>> bitfinance_list_bill_series(
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.ListBillSeriesAsync(organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Gets a bill by ID. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<BillResponse> bitfinance_get_bill(
        [Description("Bill ID.")] Guid billId,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.GetBillAsync(billId, organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Creates a one-time, recurring, or installment bill. Omit frequency and installments for a one-time bill; provide frequency only for an indefinite recurring series; provide both for a fixed installment series. For series, dueDate is the first occurrence date and amountDue is the amount per occurrence. Status, paymentDate, and amountPaid only configure one-time bills. Valid categories: " + BillCategories + ". Valid statuses: " + BillStatuses + ". Valid frequencies: " + BillFrequencies + ".")]
    public Task<BillResponse> bitfinance_create_bill(
        [Description("Bill description.")] string description,
        [Description("Bill category.")] string category,
        [Description("Bill status.")] string status,
        [Description("Bill due date as an ISO 8601 calendar date, e.g. 2026-08-05. Any time or offset component is ignored; the date is kept as written.")] DateTimeOffset dueDate,
        [Description("Amount due.")] decimal amountDue,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Optional payment date/time as ISO 8601. Applies only to one-time bills.")] DateTimeOffset? paymentDate = null,
        [Description("Optional amount already paid. Applies only to one-time bills.")] decimal? amountPaid = null,
        [Description("Optional recurrence frequency. Omit for a one-time bill. Valid values: " + BillFrequencies + ".")] BillFrequency? frequency = null,
        [Description("Optional positive installment count. Requires frequency; omit for an indefinite recurring series.")] int? installments = null,
        [Description("Optional notes, up to 2000 characters. Copied to every generated occurrence for a bill series.")] string? notes = null,
        CancellationToken cancellationToken = default)
    {
        var request = new CreateBillRequest(
            description,
            category,
            status,
            ToCalendarDate(dueDate),
            paymentDate,
            amountDue,
            amountPaid,
            frequency,
            installments,
            notes);
        return _apiClient.CreateBillAsync(request, organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Updates one generated bill occurrence. This does not change other occurrences or the bill series schedule. Valid categories: " + BillCategories + ". Valid statuses: " + BillStatuses + ".")]
    public Task<UpdateBillResponse> bitfinance_update_bill(
        [Description("Bill ID.")] Guid billId,
        [Description("Bill description.")] string description,
        [Description("Bill category.")] string category,
        [Description("Bill status.")] string status,
        [Description("Bill due date as an ISO 8601 calendar date, e.g. 2026-08-05. Any time or offset component is ignored; the date is kept as written.")] DateTimeOffset dueDate,
        [Description("Amount due.")] decimal amountDue,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Optional payment date/time as ISO 8601.")] DateTimeOffset? paymentDate = null,
        [Description("Optional amount already paid.")] decimal? amountPaid = null,
        [Description("Optional notes, up to 2000 characters. Omit to preserve the current value; pass an empty string to clear.")] string? notes = null,
        CancellationToken cancellationToken = default)
    {
        var request = new UpdateBillRequest(description, category, status, ToCalendarDate(dueDate), paymentDate, amountDue, amountPaid, notes);
        return _apiClient.UpdateBillAsync(billId, request, organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Deletes one bill occurrence and its associated documents. Deleting a generated occurrence does not stop its bill series; use bitfinance_stop_bill_series to stop future generation. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public async Task<DeleteBillResponse> bitfinance_delete_bill(
        [Description("Bill ID.")] Guid billId,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        await _apiClient.DeleteBillAsync(billId, organizationId, cancellationToken);
        return new DeleteBillResponse(true, billId);
    }

    [McpServerTool]
    [Description("Stops a recurring or installment bill series from generating future occurrences and deletes its unpaid occurrences due after today, along with their documents. Past, current, and paid occurrences are preserved. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public async Task<StopBillSeriesResponse> bitfinance_stop_bill_series(
        [Description("Bill series ID, available as billSeriesId on a generated bill.")] Guid seriesId,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        await _apiClient.StopBillSeriesAsync(seriesId, organizationId, cancellationToken);
        return new StopBillSeriesResponse(true, seriesId);
    }

    [McpServerTool]
    [Description("Uploads a document to a bill from base64 content supplied by a remote agent. Valid file categories: " + FileCategories + ". Allowed extensions: .pdf, .jpg, .jpeg, .png, .doc, .docx. Maximum decoded file size: 10 MB.")]
    public Task<UploadDocumentResponse> bitfinance_upload_bill_document(
        [Description("Bill ID.")] Guid billId,
        [Description("Original file name, including extension.")] string fileName,
        [Description("Base64-encoded file content. Data URLs are accepted.")] string base64Content,
        [Description("File category.")] string fileCategory,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Optional MIME content type. Inferred from file extension or data URL when omitted.")] string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.UploadBillDocumentAsync(billId, fileName, base64Content, fileCategory, organizationId, contentType, cancellationToken);
    }

    [McpServerTool]
    [Description("Gets a temporary signed URL for downloading a bill document. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<DocumentDownloadUrlResponse> bitfinance_get_bill_document_download_url(
        [Description("Bill ID.")] Guid billId,
        [Description("Document/attachment ID.")] Guid documentId,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.GetBillDocumentDownloadUrlAsync(billId, documentId, organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Deletes a document attached to a bill. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public async Task<DeleteBillDocumentResponse> bitfinance_delete_bill_document(
        [Description("Bill ID.")] Guid billId,
        [Description("Document/attachment ID.")] Guid documentId,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        await _apiClient.DeleteBillDocumentAsync(billId, documentId, organizationId, cancellationToken);
        return new DeleteBillDocumentResponse(true, documentId);
    }

    [McpServerTool]
    [Description("Lists expenses for an organization with optional paging, date, status, description, and payment-method filtering. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<ExpensePageResponse> bitfinance_list_expenses(
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Page number, starting at 1.")] int page = 1,
        [Description("Page size. Default is 20.")] int pageSize = 20,
        [Description("Optional start date/time filter as ISO 8601.")] DateTimeOffset? from = null,
        [Description("Optional end date/time filter as ISO 8601.")] DateTimeOffset? to = null,
        [Description("Optional expense status. Valid values: " + ExpenseStatuses + ".")] string? status = null,
        [Description("Optional description search text (case-insensitive contains).")] string? description = null,
        [Description("Optional payment method. Valid values: " + PaymentMethods + ".")] string? paymentMethod = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.ListExpensesAsync(organizationId, page, pageSize, from, to, status, description, paymentMethod, cancellationToken);
    }

    [McpServerTool]
    [Description("Gets an expense by ID. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<ExpenseResponse> bitfinance_get_expense(
        [Description("Expense ID.")] Guid expenseId,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.GetExpenseAsync(expenseId, organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Creates an expense. Valid categories: " + ExpenseCategories + ". Valid statuses: " + ExpenseStatuses + ". The expense is recorded as created by the authenticated agent user.")]
    public Task<ExpenseResponse> bitfinance_create_expense(
        [Description("Expense description.")] string description,
        [Description("Expense category.")] string category,
        [Description("Expense amount.")] decimal amount,
        [Description("Expense status.")] string status,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Optional occurrence date/time as ISO 8601. Defaults to backend current UTC time when omitted.")] DateTimeOffset? occurredAt = null,
        [Description("Optional notes, up to 2000 characters.")] string? notes = null,
        [Description("Optional payment method. Valid values: " + PaymentMethods + ".")] string? paymentMethod = null,
        CancellationToken cancellationToken = default)
    {
        var request = new CreateExpenseRequest(description, category, amount, status, occurredAt, notes, paymentMethod);
        return _apiClient.CreateExpenseAsync(request, organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Creates multiple expenses in a single atomic batch: either all are created or none are. Maximum 100 items per batch. Valid categories: " + ExpenseCategories + ". Valid statuses: " + ExpenseStatuses + ". The expenses are recorded as created by the authenticated agent user.")]
    public Task<CreateExpensesBatchResponse> bitfinance_create_expenses(
        [Description("The expenses to create. Each item requires description, category, amount and status; occurredAt (ISO 8601), notes (up to 2000 characters) and paymentMethod (" + PaymentMethods + ") are optional.")] IReadOnlyList<CreateExpenseBatchItemRequest> items,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        var request = new CreateExpensesBatchRequest(items);
        return _apiClient.CreateExpensesBatchAsync(request, organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Updates an expense. Omit notes or paymentMethod to preserve the current value; pass an empty string to clear. Valid categories: " + ExpenseCategories + ". Valid statuses: " + ExpenseStatuses + ". Valid payment methods: " + PaymentMethods + ".")]
    public Task<ExpenseResponse> bitfinance_update_expense(
        [Description("Expense ID.")] Guid expenseId,
        [Description("Expense description.")] string description,
        [Description("Expense category.")] string category,
        [Description("Expense amount.")] decimal amount,
        [Description("Expense status.")] string status,
        [Description("Expense occurrence date/time as ISO 8601.")] DateTimeOffset occurredAt,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Optional notes, up to 2000 characters.")] string? notes = null,
        [Description("Optional payment method. Valid values: " + PaymentMethods + ".")] string? paymentMethod = null,
        CancellationToken cancellationToken = default)
    {
        var request = new UpdateExpenseRequest(
            description,
            category,
            amount,
            status,
            occurredAt,
            notes,
            paymentMethod);
        return _apiClient.UpdateExpenseAsync(expenseId, request, organizationId, cancellationToken);
    }

    [McpServerTool]
    [Description("Uploads a document to an expense from base64 content supplied by a remote agent. Available on Basic and Premium plans. Valid file categories: " + FileCategories + ". Allowed extensions: .pdf, .jpg, .jpeg, .png, .doc, .docx. Maximum decoded file size: 10 MB.")]
    public Task<UploadDocumentResponse> bitfinance_upload_expense_document(
        [Description("Expense ID.")] Guid expenseId,
        [Description("Original file name, including extension.")] string fileName,
        [Description("Base64-encoded file content. Data URLs are accepted.")] string base64Content,
        [Description("File category.")] string fileCategory,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        [Description("Optional MIME content type. Inferred from file extension or data URL when omitted.")] string? contentType = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.UploadExpenseDocumentAsync(
            expenseId,
            fileName,
            base64Content,
            fileCategory,
            organizationId,
            contentType,
            cancellationToken);
    }

    [McpServerTool]
    [Description("Gets a temporary signed URL for downloading an expense document. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public Task<DocumentDownloadUrlResponse> bitfinance_get_expense_document_download_url(
        [Description("Expense ID.")] Guid expenseId,
        [Description("Document/attachment ID.")] Guid documentId,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        return _apiClient.GetExpenseDocumentDownloadUrlAsync(
            expenseId,
            documentId,
            organizationId,
            cancellationToken);
    }

    [McpServerTool]
    [Description("Deletes a document attached to an expense. When organizationId is omitted, uses the API key's organization if it has only one.")]
    public async Task<DeleteExpenseDocumentResponse> bitfinance_delete_expense_document(
        [Description("Expense ID.")] Guid expenseId,
        [Description("Document/attachment ID.")] Guid documentId,
        [Description("Optional organization ID. Can be omitted when the API key has a single organization.")] Guid? organizationId = null,
        CancellationToken cancellationToken = default)
    {
        await _apiClient.DeleteExpenseDocumentAsync(
            expenseId,
            documentId,
            organizationId,
            cancellationToken);
        return new DeleteExpenseDocumentResponse(true, documentId);
    }

    // The API stores due dates as calendar dates in the organization's time zone. Sending only the date the
    // agent wrote avoids the API re-interpreting an offset (e.g. 2026-08-05T00:00Z) as the previous day.
    private static DateOnly ToCalendarDate(DateTimeOffset value) => DateOnly.FromDateTime(value.DateTime);
}
