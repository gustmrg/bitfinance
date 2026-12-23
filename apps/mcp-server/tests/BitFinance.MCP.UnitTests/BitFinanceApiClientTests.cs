using System.Net;
using System.Net.Http.Headers;
using System.Text;
using BitFinance.MCP.Configuration;
using BitFinance.MCP.Models;
using BitFinance.MCP.Services;
using Xunit;

namespace BitFinance.MCP.UnitTests;

public class BitFinanceApiClientTests
{
    [Fact]
    public async Task UploadExpenseDocument_DataUrl_SendsExpectedMultipartRequest()
    {
        var organizationId = Guid.NewGuid();
        var expenseId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.OK,
            $$"""
            {
              "id": "{{Guid.NewGuid()}}",
              "fileName": "receipt.png",
              "contentType": "image/png",
              "fileCategory": "Receipt",
              "attachmentType": "ExpenseDocument"
            }
            """));
        var client = CreateClient(handler);
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        var result = await client.UploadExpenseDocumentAsync(
            expenseId,
            "receipt.png",
            $"data:image/png;base64,{Convert.ToBase64String(bytes)}",
            "Receipt",
            organizationId: organizationId);

        Assert.Equal("receipt.png", result.FileName);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal(
            $"/api/v1/organizations/{organizationId}/expenses/{expenseId}/documents",
            handler.RequestUri?.AbsolutePath);
        Assert.Contains("name=File", handler.RequestBody);
        Assert.Contains("filename=receipt.png", handler.RequestBody);
        Assert.Contains("name=FileCategory", handler.RequestBody);
        Assert.Contains("Receipt", handler.RequestBody);
    }

    [Fact]
    public async Task UploadExpenseDocument_OversizedPayload_DoesNotSendRequest()
    {
        var handler = new RecordingHandler(_ => throw new InvalidOperationException("HTTP should not run."));
        var client = CreateClient(handler);
        var payload = Convert.ToBase64String(new byte[10 * 1024 * 1024 + 1]);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.UploadExpenseDocumentAsync(
                Guid.NewGuid(),
                "receipt.png",
                payload,
                "Receipt",
                organizationId: Guid.NewGuid()));

        Assert.Contains("10 MB or smaller", exception.Message);
        Assert.Null(handler.Method);
    }

    [Theory]
    [InlineData("receipt.webp", "AAAA", "extension must be one of")]
    [InlineData("receipt.png", "not-base64", "valid base64")]
    public async Task UploadExpenseDocument_InvalidInput_DoesNotSendRequest(
        string fileName,
        string base64Content,
        string expectedMessage)
    {
        var handler = new RecordingHandler(_ => throw new InvalidOperationException("HTTP should not run."));
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAnyAsync<Exception>(() =>
            client.UploadExpenseDocumentAsync(
                Guid.NewGuid(),
                fileName,
                base64Content,
                "Receipt",
                organizationId: Guid.NewGuid()));

        Assert.Contains(expectedMessage, exception.Message);
        Assert.Null(handler.Method);
    }

    [Fact]
    public async Task ExpenseDocumentLifecycle_UsesExpectedRoutes()
    {
        var organizationId = Guid.NewGuid();
        var expenseId = Guid.NewGuid();
        var documentId = Guid.NewGuid();
        var handler = new RecordingHandler(request =>
            request.Method == HttpMethod.Get
                ? JsonResponse(
                    HttpStatusCode.OK,
                    $$"""
                    {
                      "url": "https://storage.example/document",
                      "fileName": "receipt.png",
                      "contentType": "image/png",
                      "expiresAt": "2026-07-26T12:00:00Z"
                    }
                    """)
                : new HttpResponseMessage(HttpStatusCode.NoContent));
        var client = CreateClient(handler);

        var download = await client.GetExpenseDocumentDownloadUrlAsync(expenseId, documentId, organizationId: organizationId);

        Assert.Equal("receipt.png", download.FileName);
        Assert.Equal(
            $"/api/v1/organizations/{organizationId}/expenses/{expenseId}/documents/{documentId}/download-url",
            handler.RequestUri?.AbsolutePath);

        await client.DeleteExpenseDocumentAsync(expenseId, documentId, organizationId: organizationId);

        Assert.Equal(HttpMethod.Delete, handler.Method);
        Assert.Equal(
            $"/api/v1/organizations/{organizationId}/expenses/{expenseId}/documents/{documentId}",
            handler.RequestUri?.AbsolutePath);
    }

    [Fact]
    public async Task UploadExpenseDocument_FreePlanResponse_ReturnsSanitizedForbiddenError()
    {
        var handler = new RecordingHandler(_ =>
            JsonResponse(
                HttpStatusCode.Forbidden,
                """{"error":"PRIVATE_RESPONSE_BODY_SENTINEL"}"""));
        var client = CreateClient(handler);

        var exception = await Assert.ThrowsAsync<BitFinanceApiException>(() =>
            client.UploadExpenseDocumentAsync(
                Guid.NewGuid(),
                "receipt.png",
                Convert.ToBase64String(new byte[] { 0x89, 0x50, 0x4E, 0x47 }),
                "Receipt",
                organizationId: Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.Forbidden, exception.StatusCode);
        Assert.Contains("403 Forbidden", exception.Message);
        Assert.DoesNotContain("PRIVATE_RESPONSE_BODY_SENTINEL", exception.Message);
        Assert.DoesNotContain("PRIVATE_RESPONSE_BODY_SENTINEL", exception.ToString());
    }

    [Fact]
    public async Task CreateExpensesBatch_PostsItemsToBatchRouteAndDeserializesResponse()
    {
        var organizationId = Guid.NewGuid();
        var expenseId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.Created,
            $$"""
            {
              "data": [
                {
                  "id": "{{expenseId}}",
                  "description": "Rent",
                  "category": "Housing",
                  "status": "Pending",
                  "paymentMethod": null,
                  "amount": 1500,
                  "occurredAt": "2026-09-13T12:00:00Z",
                  "createdBy": "Test User",
                  "attachments": []
                }
              ]
            }
            """));
        var client = CreateClient(handler);

        var response = await client.CreateExpensesBatchAsync(new CreateExpensesBatchRequest(
            [
                new CreateExpenseBatchItemRequest("Rent", "Housing", 1500m, "Pending"),
                new CreateExpenseBatchItemRequest(
                    "Utilities", "Utilities", 200m, "Paid", Notes: "electricity", PaymentMethod: "DebitCard"),
            ]), organizationId: organizationId);

        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal($"/api/v1/organizations/{organizationId}/expenses/batch", handler.RequestUri?.AbsolutePath);
        Assert.DoesNotContain("createdBy", handler.RequestBody);
        Assert.Contains("\"description\":\"Rent\"", handler.RequestBody);
        Assert.Contains("\"paymentMethod\":\"DebitCard\"", handler.RequestBody);
        var expense = Assert.Single(response.Data);
        Assert.Equal(expenseId, expense.Id);
        Assert.Equal("Test User", expense.CreatedBy);
    }

    [Fact]
    public async Task GetDashboardSummary_UsesExpectedRouteAndQueryAndDeserializesResponse()
    {
        var organizationId = Guid.NewGuid();
        var from = new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero);
        var to = new DateTimeOffset(2026, 8, 31, 23, 59, 59, TimeSpan.Zero);
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.OK,
            """
            {
              "monthlyBudget": 5000,
              "spentThisMonth": 3250.50,
              "spentOnBills": 1800,
              "remainingBudget": 1749.50,
              "spentPercentage": 65,
              "upcomingBillsAmount": 720,
              "upcomingBillsCount": 3
            }
            """));
        var client = CreateClient(handler);

        var summary = await client.GetDashboardSummaryAsync(organizationId, from, to);

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal($"/api/v1/organizations/{organizationId}/dashboard/summary", handler.RequestUri?.AbsolutePath);
        Assert.Contains("from=2026-08-01T00%3A00%3A00.0000000Z", handler.RequestUri?.Query);
        Assert.Contains("to=2026-08-31T23%3A59%3A59.0000000Z", handler.RequestUri?.Query);
        Assert.Equal(5000m, summary.MonthlyBudget);
        Assert.Equal(3250.50m, summary.SpentThisMonth);
        Assert.Equal(1800m, summary.SpentOnBills);
        Assert.Equal(1749.50m, summary.RemainingBudget);
        Assert.Equal(65, summary.SpentPercentage);
        Assert.Equal(720m, summary.UpcomingBillsAmount);
        Assert.Equal(3, summary.UpcomingBillsCount);
    }

    [Fact]
    public async Task GetUpcomingBillsAndRecentExpenses_ForwardOptionalDateRange()
    {
        var organizationId = Guid.NewGuid();
        var from = new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero);
        var to = new DateTimeOffset(2026, 8, 31, 23, 59, 59, TimeSpan.Zero);
        var handler = new RecordingHandler(_ => JsonResponse(HttpStatusCode.OK, """{"data":[]}"""));
        var client = CreateClient(handler);

        await client.GetUpcomingBillsAsync(organizationId, from, to);
        Assert.Equal($"/api/v1/organizations/{organizationId}/dashboard/upcoming-bills", handler.RequestUri?.AbsolutePath);
        Assert.Contains("from=2026-08-01T00%3A00%3A00.0000000Z", handler.RequestUri?.Query);
        Assert.Contains("to=2026-08-31T23%3A59%3A59.0000000Z", handler.RequestUri?.Query);

        await client.GetRecentExpensesAsync(organizationId, from, to);
        Assert.Equal($"/api/v1/organizations/{organizationId}/dashboard/recent-expenses", handler.RequestUri?.AbsolutePath);
        Assert.Contains("from=2026-08-01T00%3A00%3A00.0000000Z", handler.RequestUri?.Query);
        Assert.Contains("to=2026-08-31T23%3A59%3A59.0000000Z", handler.RequestUri?.Query);
    }

    [Fact]
    public async Task GetSpendingReport_UsesExpectedRouteAndDeserializesReport()
    {
        var organizationId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.OK,
            """
            {
              "from": "2026-03-01",
              "to": "2026-08-31",
              "monthlyBudget": 4500,
              "months": [
                { "year": 2026, "month": 8, "expensesTotal": 1200.50, "billsTotal": 2100, "billsPaidTotal": 1900 }
              ],
              "expenseCategories": [
                { "category": "Food", "total": 800.50, "count": 12 }
              ],
              "billCategories": [
                { "category": "Housing", "total": 1500, "count": 1 }
              ]
            }
            """));
        var client = CreateClient(handler);

        var report = await client.GetSpendingReportAsync(organizationId, months: 6);

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal($"/api/v1/organizations/{organizationId}/reports", handler.RequestUri?.AbsolutePath);
        Assert.Equal("?months=6", handler.RequestUri?.Query);
        Assert.Equal(new DateOnly(2026, 3, 1), report.From);
        Assert.Equal(new DateOnly(2026, 8, 31), report.To);
        Assert.Equal(4500m, report.MonthlyBudget);
        var month = Assert.Single(report.Months);
        Assert.Equal(1200.50m, month.ExpensesTotal);
        Assert.Equal(2100m, month.BillsTotal);
        Assert.Equal(1900m, month.BillsPaidTotal);
        Assert.Equal("Food", Assert.Single(report.ExpenseCategories).Category);
        Assert.Equal("Housing", Assert.Single(report.BillCategories).Category);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(25)]
    public async Task GetSpendingReport_InvalidMonths_DoesNotSendRequest(int months)
    {
        var handler = new RecordingHandler(_ => throw new InvalidOperationException("HTTP should not run."));
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            client.GetSpendingReportAsync(Guid.NewGuid(), months));

        Assert.Null(handler.Method);
    }

    [Fact]
    public async Task ListBills_ForwardsTypeFilterAndDeserializesSummary()
    {
        var organizationId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.OK,
            """
            {
              "data": [],
              "page": 1,
              "pageSize": 50,
              "totalRecords": 0,
              "totalPages": 0,
              "summary": {
                "toPay": 950.25,
                "overdue": 150,
                "nextSevenDays": 300,
                "paid": 2400
              }
            }
            """));
        var client = CreateClient(handler);

        var result = await client.ListBillsAsync(organizationId, page: 1, pageSize: 50, type: "Recurring");

        Assert.Equal($"/api/v1/organizations/{organizationId}/bills", handler.RequestUri?.AbsolutePath);
        Assert.Contains("type=Recurring", handler.RequestUri?.Query);
        Assert.Equal(950.25m, result.Summary.ToPay);
        Assert.Equal(150m, result.Summary.Overdue);
        Assert.Equal(300m, result.Summary.NextSevenDays);
        Assert.Equal(2400m, result.Summary.Paid);
    }

    [Fact]
    public async Task ListBillSeries_UsesExpectedRouteAndDeserializesSeries()
    {
        var organizationId = Guid.NewGuid();
        var seriesId = Guid.NewGuid();
        var nextBillId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.OK,
            $$"""
            [
              {
                "id": "{{seriesId}}",
                "description": "Internet",
                "category": "Utilities",
                "frequency": "Monthly",
                "type": "Recurring",
                "amountDue": 129.90,
                "startDate": "2026-01-10",
                "totalOccurrences": null,
                "generatedOccurrences": 8,
                "isActive": true,
                "stoppedAt": null,
                "nextBillId": "{{nextBillId}}",
                "nextDueDate": "2026-09-10"
              }
            ]
            """));
        var client = CreateClient(handler);

        var series = await client.ListBillSeriesAsync(organizationId);

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal($"/api/v1/organizations/{organizationId}/bills/series", handler.RequestUri?.AbsolutePath);
        var item = Assert.Single(series);
        Assert.Equal(seriesId, item.Id);
        Assert.Equal("Internet", item.Description);
        Assert.Equal("Monthly", item.Frequency);
        Assert.Equal("Recurring", item.Type);
        Assert.Equal(129.90m, item.AmountDue);
        Assert.Equal(new DateOnly(2026, 1, 10), item.StartDate);
        Assert.Null(item.TotalOccurrences);
        Assert.Equal(8, item.GeneratedOccurrences);
        Assert.True(item.IsActive);
        Assert.Equal(nextBillId, item.NextBillId);
        Assert.Equal(new DateOnly(2026, 9, 10), item.NextDueDate);
    }

    [Fact]
    public async Task GetBudget_Configured_ReturnsConfiguredStatusAndBudget()
    {
        var organizationId = Guid.NewGuid();
        var budgetId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.OK,
            $$"""
            {
              "id": "{{budgetId}}",
              "organizationId": "{{organizationId}}",
              "amount": 6000,
              "createdAt": "2026-07-01T12:00:00Z",
              "updatedAt": "2026-08-01T15:30:00Z"
            }
            """));
        var client = CreateClient(handler);

        var status = await client.GetBudgetAsync(organizationId);

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal($"/api/v1/organizations/{organizationId}/budget", handler.RequestUri?.AbsolutePath);
        Assert.True(status.Configured);
        Assert.NotNull(status.Budget);
        Assert.Equal(budgetId, status.Budget!.Id);
        Assert.Equal(6000m, status.Budget.Amount);
    }

    [Fact]
    public async Task GetBudget_NotFound_ReturnsUnconfiguredStatus()
    {
        var organizationId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        var client = CreateClient(handler);

        var status = await client.GetBudgetAsync(organizationId);

        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal($"/api/v1/organizations/{organizationId}/budget", handler.RequestUri?.AbsolutePath);
        Assert.False(status.Configured);
        Assert.Null(status.Budget);
    }

    [Fact]
    public async Task UpsertBudget_PutsAmountAndDeserializesResponse()
    {
        var organizationId = Guid.NewGuid();
        var budgetId = Guid.NewGuid();
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.OK,
            $$"""
            {
              "id": "{{budgetId}}",
              "organizationId": "{{organizationId}}",
              "amount": 7500.50,
              "createdAt": "2026-07-01T12:00:00Z",
              "updatedAt": "2026-08-15T10:00:00Z"
            }
            """));
        var client = CreateClient(handler);

        var budget = await client.UpsertBudgetAsync(7500.50m, organizationId);

        Assert.Equal(HttpMethod.Put, handler.Method);
        Assert.Equal($"/api/v1/organizations/{organizationId}/budget", handler.RequestUri?.AbsolutePath);
        Assert.Contains("\"amount\":7500.50", handler.RequestBody);
        Assert.Equal(budgetId, budget.Id);
        Assert.Equal(7500.50m, budget.Amount);
    }

    [Fact]
    public async Task UpsertBudget_NegativeAmount_DoesNotSendRequest()
    {
        var handler = new RecordingHandler(_ => throw new InvalidOperationException("HTTP should not run."));
        var client = CreateClient(handler);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            client.UpsertBudgetAsync(-10m, Guid.NewGuid()));

        Assert.Null(handler.Method);
    }

    private static BitFinanceApiClient CreateClient(RecordingHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.example")
        };
        return new BitFinanceApiClient(
            new StaticHttpClientFactory(httpClient),
            new BitFinanceOptions
            {
                ApiBaseUrl = httpClient.BaseAddress
            });
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

    private sealed class StaticHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class RecordingHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public Uri? RequestUri { get; private set; }
        public AuthenticationHeaderValue? Authorization { get; private set; }
        public string RequestBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Method = request.Method;
            RequestUri = request.RequestUri;
            Authorization = request.Headers.Authorization;
            RequestBody = request.Content is null
                ? string.Empty
                : await request.Content.ReadAsStringAsync(cancellationToken);
            return responseFactory(request);
        }
    }
}
