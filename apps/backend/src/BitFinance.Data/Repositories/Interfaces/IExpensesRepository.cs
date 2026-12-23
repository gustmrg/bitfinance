using BitFinance.Business.Entities;
using BitFinance.Business.Enums;

namespace BitFinance.Data.Repositories.Interfaces;

public interface IExpensesRepository
{
    Task<List<Expense>> GetAllAsync(Guid organizationId);
    Task<(List<Expense> Items, int TotalCount, int SummaryCount, decimal TotalAmount)> GetAllByOrganizationAsync(
        Guid organizationId,
        int page,
        int pageSize,
        DateTime? startDate = null,
        DateTime? endDate = null,
        ExpenseStatus? status = null,
        string? description = null,
        PaymentMethod? paymentMethod = null);
    Task<List<Expense>> GetRecentExpenses(Guid organizationId, DateTime? startDate = null, DateTime? endDate = null);
    Task<decimal> GetTotalAmountAsync(Guid organizationId, DateTime? startDate = null, DateTime? endDate = null);
    Task<Expense?> GetByIdAsync(Guid expenseId);
    /// <summary>
    /// Returns the expense only when it belongs to the given organization.
    /// </summary>
    Task<Expense?> GetByIdAsync(Guid expenseId, Guid organizationId);
    Task<Expense> CreateAsync(Expense expense);
    Task<List<Expense>> CreateRangeAsync(List<Expense> expenses);
    Task<Expense> UpdateAsync(Expense expense);
    Task DeleteAsync(Expense expense);
    Task<List<Expense>> GetForReportAsync(Guid organizationId, DateTime startUtc, DateTime endUtc);
    Task<int> GetMonthlyCountByOrganizationAsync(Guid organizationId, DateTime monthStartUtc, DateTime monthEndUtc);
}
