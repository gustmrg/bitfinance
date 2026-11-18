using System.ComponentModel;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace BitFinance.MCP.Prompts;

[McpServerPromptType]
public sealed class BitFinancePrompts
{
    [McpServerPrompt]
    [Description("Runs a structured monthly financial review using dashboard summary, multi-month spending trends, upcoming bills, and active bill series.")]
    public PromptMessage bitfinance_monthly_review(
        [Description("Optional organization ID. Omit when the API key has a single organization.")] string? organizationId = null,
        [Description("Optional number of historical months to compare (1 to 24). Defaults to 6.")] string? months = null)
    {
        var windowMonths = ParseMonths(months, defaultMonths: 6);
        var scopeInstruction = BuildOrganizationScopeInstruction(organizationId);

        var text = $"""
            Perform a monthly financial review for BitFinance.
            {scopeInstruction}

            Steps:
            1. Call `bitfinance_get_dashboard_summary` for the current period to inspect total spent, paid bills, configured monthly budget, remaining budget, and upcoming bills totals.
            2. Call `bitfinance_get_spending_report` with `months: {windowMonths}` to compare this month against the last {windowMonths} months and inspect expense and bill category breakdowns.
            3. Call `bitfinance_get_upcoming_bills` to check the open bills due this month, and `bitfinance_list_bills` with `status: overdue` to include overdue bills from earlier months.
            4. Call `bitfinance_list_bill_series` to verify active recurring and installment commitments.

            Output structure:
            - **Executive summary**: spent so far vs. monthly budget (or note if no budget is configured), plus remaining open bills this month.
            - **Month-over-month trend & anomalies**: highlight categories or totals significantly above or below the {windowMonths}-month average.
            - **Immediate attention**: list any overdue or soon-due bills with due dates and amounts.
            - **Actionable recommendations**: 2-4 concrete suggestions based strictly on the retrieved numbers.

            Do not modify any records unless the user explicitly asks you to.
            """;

        return CreateUserMessage(text);
    }

    [McpServerPrompt]
    [Description("Projects end-of-month spending against the organization's monthly budget using current spend, open bills, active series, and historical run rate.")]
    public PromptMessage bitfinance_budget_forecast(
        [Description("Optional organization ID. Omit when the API key has a single organization.")] string? organizationId = null,
        [Description("Optional number of historical months for baseline run rate (1 to 24). Defaults to 3.")] string? months = null)
    {
        var windowMonths = ParseMonths(months, defaultMonths: 3);
        var scopeInstruction = BuildOrganizationScopeInstruction(organizationId);

        var text = $"""
            Build an end-of-month budget forecast for BitFinance.
            {scopeInstruction}

            Steps:
            1. Call `bitfinance_get_budget` and `bitfinance_get_dashboard_summary` to retrieve the configured monthly budget, spent amount so far, and remaining open bills in the current month.
            2. Call `bitfinance_get_upcoming_bills` and `bitfinance_list_bill_series` to confirm all remaining scheduled bills due before month end.
            3. Call `bitfinance_get_spending_report` with `months: {windowMonths}` to estimate typical monthly variable expenses over the last {windowMonths} months.

            Analysis to deliver:
            - **Committed total**: already spent + unpaid bills still due this month.
            - **Projected end-of-month total**: committed total + estimated remaining variable expenses (explain the assumption clearly using current daily pace and the {windowMonths}-month baseline).
            - **Budget variance**: projected surplus or deficit against the monthly budget. If no budget is configured, recommend a realistic monthly budget based on historical totals.
            - **Concrete adjustments**: which variable categories have the most room to adjust before month end.

            Do not call `bitfinance_upsert_budget` unless the user explicitly confirms the new budget amount.
            """;

        return CreateUserMessage(text);
    }

    [McpServerPrompt]
    [Description("Audits active recurring/installment bill series and scans recent expenses to uncover untracked subscriptions or fixed costs.")]
    public PromptMessage bitfinance_audit_recurring_costs(
        [Description("Optional organization ID. Omit when the API key has a single organization.")] string? organizationId = null,
        [Description("Optional number of recent months of expenses to scan (1 to 24). Defaults to 3.")] string? months = null)
    {
        var windowMonths = ParseMonths(months, defaultMonths: 3);
        var scopeInstruction = BuildOrganizationScopeInstruction(organizationId);

        var text = $"""
            Audit recurring costs and subscriptions in BitFinance.
            {scopeInstruction}

            Steps:
            1. Call `bitfinance_list_bill_series` to list all recurring and installment series (active and stopped).
            2. Call `bitfinance_list_expenses` covering the last {windowMonths} months (paginate if `totalPages > 1`) to identify repeated expenses with similar descriptions and amounts across months.
            3. Optionally call `bitfinance_get_spending_report` with `months: {windowMonths}` for overall fixed-vs-variable share.

            Report to produce:
            - **Active recurring commitments**: table of active recurring and installment series with frequency, amount, normalized monthly cost, and next due date (plus remaining installments where applicable).
            - **Estimated monthly fixed total**: sum of active normalized monthly commitments.
            - **Potential untracked recurring expenses**: repeated expenses found in the last {windowMonths} months that are not yet tracked as a bill series.
            - **Optimization candidates**: possible duplicate subscriptions, price increases, or series worth reviewing/stopping.

            Never create a bill series or call `bitfinance_stop_bill_series` without explicit user confirmation.
            """;

        return CreateUserMessage(text);
    }

    [McpServerPrompt]
    [Description("Guides safe, duplicate-checked batch import of expenses from a bank statement or credit card bill provided by the user.")]
    public PromptMessage bitfinance_import_statement(
        [Description("Optional organization ID. Omit when the API key has a single organization.")] string? organizationId = null)
    {
        var scopeInstruction = BuildOrganizationScopeInstruction(organizationId);

        var text = $"""
            Import transactions from a user-provided bank statement, credit card bill, CSV, or receipt list into BitFinance safely.
            {scopeInstruction}

            Steps:
            1. If the user has not provided the statement data yet, ask them to paste or attach it.
            2. Parse each transaction into:
               - `description` (clean, human-readable merchant/item name)
               - `amount` (positive decimal)
               - `occurredAt` (the transaction date at noon UTC, such as `2026-12-01T12:00:00Z`; a date without a time can land on the previous day)
               - `category` (one of: Housing, Transportation, Food, Utilities, Clothing, Healthcare, Insurance, Personal, Debt, Savings, Education, Entertainment, Travel, Pets, Gifts, Miscellaneous, Subscriptions, Taxes)
               - `paymentMethod` (one of: Cash, CreditCard, DebitCard, Pix, BankTransfer, Boleto, Other — infer when clear)
               - `status` (`Paid` unless explicitly pending)
               - `notes` (optional extra details, max 2000 chars)
            3. Before creating anything, call `bitfinance_list_expenses` from the statement's first day at 00:00:00 to its last day at 23:59:59, both with the user's UTC offset (such as `2026-12-31T23:59:59-03:00`), and paginate if `totalPages > 1`, to check for existing records and flag potential duplicates (matching date, amount, and similar description).
            4. Present a clear preview table of all proposed items, grouped or summarized with item count, total amount, flagged duplicates (excluded by default), and any uncertain categories.
            5. Wait for explicit user confirmation before writing. Once confirmed, create the approved expenses in atomic batches of at most 100 items using `bitfinance_create_expenses`.
            """;

        return CreateUserMessage(text);
    }

    private static PromptMessage CreateUserMessage(string text) =>
        new()
        {
            Role = Role.User,
            Content = new TextContentBlock { Text = text }
        };

    private static string BuildOrganizationScopeInstruction(string? organizationId) =>
        (string.IsNullOrWhiteSpace(organizationId)
            ? "If the API key accesses more than one organization, call `bitfinance_list_organizations` first and ask which organization to use; otherwise omit `organizationId`."
            : $"Use organizationId `{organizationId.Trim()}` on all organization-scoped tool calls.")
        + " Show amounts in the organization's currency, which `bitfinance_get_organization` returns.";

    private static int ParseMonths(string? months, int defaultMonths)
    {
        if (string.IsNullOrWhiteSpace(months))
        {
            return defaultMonths;
        }

        if (!int.TryParse(months.Trim(), out var parsed) || parsed is < 1 or > 24)
        {
            throw new McpProtocolException("months must be an integer between 1 and 24.", McpErrorCode.InvalidParams);
        }

        return parsed;
    }
}
