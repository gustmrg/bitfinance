using System.Reflection;
using BitFinance.MCP.Prompts;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Xunit;

namespace BitFinance.MCP.UnitTests;

public sealed class BitFinancePromptsTests
{
    [Fact]
    public void WithPromptsFromAssembly_RegistersAllExpectedBitFinancePrompts()
    {
        var services = new ServiceCollection();
        services.AddMcpServer().WithPromptsFromAssembly(typeof(BitFinancePrompts).Assembly);

        using var provider = services.BuildServiceProvider();
        var promptNames = provider
            .GetServices<McpServerPrompt>()
            .Select(prompt => prompt.ProtocolPrompt.Name)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
            [
                "bitfinance_audit_recurring_costs",
                "bitfinance_budget_forecast",
                "bitfinance_import_statement",
                "bitfinance_monthly_review"
            ],
            promptNames);
    }

    [Fact]
    public void MonthlyReview_UsesRequestedMonthsAndOrganizationScope()
    {
        var prompts = new BitFinancePrompts();
        var orgId = Guid.NewGuid().ToString();

        var message = prompts.bitfinance_monthly_review(organizationId: orgId, months: "12");

        Assert.Equal(Role.User, message.Role);
        var text = Assert.IsType<TextContentBlock>(message.Content).Text;
        Assert.Contains(orgId, text, StringComparison.Ordinal);
        Assert.Contains("months: 12", text, StringComparison.Ordinal);
        Assert.Contains("bitfinance_get_dashboard_summary", text, StringComparison.Ordinal);
        Assert.Contains("bitfinance_get_spending_report", text, StringComparison.Ordinal);
        Assert.Contains("bitfinance_get_upcoming_bills", text, StringComparison.Ordinal);
        Assert.Contains("bitfinance_list_bill_series", text, StringComparison.Ordinal);
    }

    [Fact]
    public void BudgetForecast_OmittingOrganizationId_InstructsFallbackAndBudgetSafety()
    {
        var prompts = new BitFinancePrompts();

        var message = prompts.bitfinance_budget_forecast();

        Assert.Equal(Role.User, message.Role);
        var text = Assert.IsType<TextContentBlock>(message.Content).Text;
        Assert.Contains("bitfinance_list_organizations", text, StringComparison.Ordinal);
        Assert.Contains("bitfinance_get_budget", text, StringComparison.Ordinal);
        Assert.Contains("bitfinance_get_dashboard_summary", text, StringComparison.Ordinal);
        Assert.Contains("bitfinance_upsert_budget", text, StringComparison.Ordinal);
        Assert.Contains("months: 3", text, StringComparison.Ordinal);
    }

    [Fact]
    public void AuditRecurringCosts_ReferencesBillSeriesAndExpensesTools()
    {
        var prompts = new BitFinancePrompts();

        var message = prompts.bitfinance_audit_recurring_costs(months: "6");

        Assert.Equal(Role.User, message.Role);
        var text = Assert.IsType<TextContentBlock>(message.Content).Text;
        Assert.Contains("bitfinance_list_bill_series", text, StringComparison.Ordinal);
        Assert.Contains("bitfinance_list_expenses", text, StringComparison.Ordinal);
        Assert.Contains("bitfinance_stop_bill_series", text, StringComparison.Ordinal);
        Assert.Contains("last 6 months", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ImportStatement_EnforcesDuplicateCheckAndConfirmationBeforeBatchWrite()
    {
        var prompts = new BitFinancePrompts();

        var message = prompts.bitfinance_import_statement();

        Assert.Equal(Role.User, message.Role);
        var text = Assert.IsType<TextContentBlock>(message.Content).Text;
        Assert.Contains("bitfinance_list_expenses", text, StringComparison.Ordinal);
        Assert.Contains("bitfinance_create_expenses", text, StringComparison.Ordinal);
        Assert.Contains("100", text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("25")]
    [InlineData("-3")]
    [InlineData("invalid")]
    public void PromptsWithMonthsParameter_InvalidValue_ThrowsArgumentOutOfRangeException(string invalidMonths)
    {
        var prompts = new BitFinancePrompts();

        Assert.Throws<ArgumentOutOfRangeException>(() => prompts.bitfinance_monthly_review(months: invalidMonths));
        Assert.Throws<ArgumentOutOfRangeException>(() => prompts.bitfinance_budget_forecast(months: invalidMonths));
        Assert.Throws<ArgumentOutOfRangeException>(() => prompts.bitfinance_audit_recurring_costs(months: invalidMonths));
    }

    [Fact]
    public void EveryPublicMethodOnBitFinancePrompts_IsDecoratedAsPrompt()
    {
        var publicMethods = typeof(BitFinancePrompts)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);

        Assert.NotEmpty(publicMethods);
        Assert.All(publicMethods, method =>
            Assert.NotNull(method.GetCustomAttribute<McpServerPromptAttribute>()));
    }
}
