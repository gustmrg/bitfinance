using BitFinance.MCP.Models;

namespace BitFinance.MCP.Services;

public interface IBitFinanceApiClient
{
    Task<List<ApiKeyOrganizationResponse>> ListOrganizationsAsync(CancellationToken cancellationToken = default);
    Task<OrganizationDetailsResponse> GetOrganizationAsync(Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<BudgetStatusResponse> GetBudgetAsync(Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<BudgetResponse> UpsertBudgetAsync(decimal amount, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<DashboardSummaryResponse> GetDashboardSummaryAsync(Guid? organizationId = null, DateTimeOffset? from = null, DateTimeOffset? to = null, CancellationToken cancellationToken = default);
    Task<UpcomingBillsResponse> GetUpcomingBillsAsync(Guid? organizationId = null, DateTimeOffset? from = null, DateTimeOffset? to = null, CancellationToken cancellationToken = default);
    Task<RecentExpensesResponse> GetRecentExpensesAsync(Guid? organizationId = null, DateTimeOffset? from = null, DateTimeOffset? to = null, CancellationToken cancellationToken = default);
    Task<ReportResponse> GetSpendingReportAsync(Guid? organizationId = null, int months = 6, CancellationToken cancellationToken = default);
    Task<BillPageResponse> ListBillsAsync(Guid? organizationId = null, int page = 1, int pageSize = 100, DateTimeOffset? from = null, DateTimeOffset? to = null, string? status = null, string? description = null, string? type = null, CancellationToken cancellationToken = default);
    Task<List<BillSeriesResponse>> ListBillSeriesAsync(Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<BillResponse> GetBillAsync(Guid billId, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<BillResponse> CreateBillAsync(CreateBillRequest request, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<UpdateBillResponse> UpdateBillAsync(Guid billId, UpdateBillRequest request, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task DeleteBillAsync(Guid billId, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task StopBillSeriesAsync(Guid seriesId, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<UploadDocumentResponse> UploadBillDocumentAsync(Guid billId, string fileName, string base64Content, string fileCategory, Guid? organizationId = null, string? contentType = null, CancellationToken cancellationToken = default);
    Task<DocumentDownloadUrlResponse> GetBillDocumentDownloadUrlAsync(Guid billId, Guid documentId, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task DeleteBillDocumentAsync(Guid billId, Guid documentId, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<ExpensePageResponse> ListExpensesAsync(Guid? organizationId = null, int page = 1, int pageSize = 20, DateTimeOffset? from = null, DateTimeOffset? to = null, string? status = null, string? description = null, string? paymentMethod = null, CancellationToken cancellationToken = default);
    Task<ExpenseResponse> GetExpenseAsync(Guid expenseId, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<ExpenseResponse> CreateExpenseAsync(CreateExpenseRequest request, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<CreateExpensesBatchResponse> CreateExpensesBatchAsync(CreateExpensesBatchRequest request, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<ExpenseResponse> UpdateExpenseAsync(Guid expenseId, UpdateExpenseRequest request, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task<UploadDocumentResponse> UploadExpenseDocumentAsync(Guid expenseId, string fileName, string base64Content, string fileCategory, Guid? organizationId = null, string? contentType = null, CancellationToken cancellationToken = default);
    Task<DocumentDownloadUrlResponse> GetExpenseDocumentDownloadUrlAsync(Guid expenseId, Guid documentId, Guid? organizationId = null, CancellationToken cancellationToken = default);
    Task DeleteExpenseDocumentAsync(Guid expenseId, Guid documentId, Guid? organizationId = null, CancellationToken cancellationToken = default);
}
