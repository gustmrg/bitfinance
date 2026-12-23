# BitFinance MCP Server

BitFinance is a finance platform for tracking bills, expenses, organizations, and financial activity. This package contains the MCP server integration.

The MCP server exposes a Streamable HTTP endpoint for MCP-compatible agents and clients. It calls the BitFinance API over HTTP/HTTPS.

The server uses the MCP C# SDK 2.2.0 with stateless HTTP transport. It supports protocol revision `2026-07-28` and remains compatible with clients using the `2025-11-25` initialization handshake. Upgrading the SDK does not enable HTTPS; the Docker configuration serves HTTP on port `8090` over the private network described below.

In production, run this server beside the BitFinance API and expose only the MCP endpoint over a private network such as Tailscale. The API can stay private inside Docker networking.

## Configuration

Set these environment variables in the environment where the MCP server runs:

```bash
export BITFINANCE_API_BASE_URL="http://bitfinance-api:8080"
export BITFINANCE_API_VERSION="1"
export ASPNETCORE_URLS="http://+:8090"
```

`BITFINANCE_API_VERSION` is optional and defaults to `1`.

The server holds no credentials. Each agent sends its own personal API key, created in BitFinance under **Account → API keys**, as `Authorization: Bearer bf_...` on every request to `/mcp`. The server rejects requests without one and forwards the key to the API, which validates it on every call. Tools therefore run as the key's owner, only in the organizations the key lists, with the access level chosen for each (Read or ReadWrite). Several people can use the same server with their own keys. Revoke a key in BitFinance to cut that agent off. See `docs/api-keys.md` for the rules.

## Build

```bash
dotnet build src/BitFinance.MCP.csproj
dotnet publish src/BitFinance.MCP.csproj -c Release
```

For a Linux host without the .NET runtime, publish a self-contained build:

```bash
dotnet publish src/BitFinance.MCP.csproj -c Release -r linux-arm64 --self-contained true
```

## Run locally

From this directory, set the required environment variables and run the project:

```bash
export BITFINANCE_API_BASE_URL="https://<bitfinance-api-host>:<port>"
export ASPNETCORE_URLS="http://localhost:8090"

dotnet run --project src/BitFinance.MCP.csproj
```

This starts a Streamable HTTP MCP server at `http://localhost:8090/mcp`. Health checks are available at `http://localhost:8090/health/live` (process only) and `http://localhost:8090/health/ready` (also checks that the API is ready). Telemetry export is described in `docs/observability.md`.

After publishing, run the DLL directly:

```bash
dotnet ./src/bin/Release/net10.0/BitFinance.MCP.dll
```

## Hermes remote configuration

Configure Hermes to connect to the MCP endpoint over Tailscale:

```text
URL: http://<vps-tailnet-name-or-ip>:8090/mcp
Authorization: Bearer bf_<your-api-key>
```

Example generic remote MCP configuration:

```json
{
  "mcpServers": {
    "bitfinance": {
      "url": "http://<vps-tailnet-name-or-ip>:8090/mcp",
      "headers": {
        "Authorization": "Bearer bf_<your-api-key>"
      }
    }
  }
}
```

For production, bind the Docker port to the VPS Tailscale address and firewall port `8090` so only the Raspberry Pi tailnet IP can reach it. Do not publish the BitFinance API publicly for Hermes; keep `BITFINANCE_API_BASE_URL=http://bitfinance-api:8080` inside the MCP container.

`docker-compose.yml` in this directory runs the server in production as its own compose project, separate from the backend's. It joins the backend's Docker network (`bitfinance_bitfinance-network`) to reach the API, so start the backend stack first. Copy `.env.prod.example` to `.env` next to it and fill in the values, then run `docker compose up --no-build -d`. See `docs/deployment.md` for how releases deploy it.

## Tools

- `bitfinance_list_organizations`
- `bitfinance_get_organization`
- `bitfinance_get_budget`
- `bitfinance_upsert_budget`
- `bitfinance_get_dashboard_summary`
- `bitfinance_get_upcoming_bills`
- `bitfinance_get_recent_expenses`
- `bitfinance_get_spending_report`
- `bitfinance_list_bills`
- `bitfinance_get_bill`
- `bitfinance_create_bill`
- `bitfinance_update_bill`
- `bitfinance_delete_bill`
- `bitfinance_list_bill_series`
- `bitfinance_stop_bill_series`
- `bitfinance_upload_bill_document`
- `bitfinance_get_bill_document_download_url`
- `bitfinance_delete_bill_document`
- `bitfinance_list_expenses`
- `bitfinance_get_expense`
- `bitfinance_create_expense`
- `bitfinance_create_expenses`
- `bitfinance_update_expense`
- `bitfinance_upload_expense_document`
- `bitfinance_get_expense_document_download_url`
- `bitfinance_delete_expense_document`

## Prompts

The server also exposes built-in MCP prompts to guide agents through common financial workflows:

- `bitfinance_monthly_review` — structured monthly financial review using dashboard summary, multi-month spending trends, upcoming bills, and active bill series.
- `bitfinance_budget_forecast` — end-of-month spending projection against the organization's configured monthly budget.
- `bitfinance_audit_recurring_costs` — audit of active recurring/installment bill series and recent expenses to uncover untracked subscriptions or fixed costs.
- `bitfinance_import_statement` — guided, duplicate-checked batch import of expenses from a user-provided bank statement or credit card bill.

Bill and expense document uploads accept base64 content from a remote agent, so the file does not need to exist on the MCP server filesystem. Supported document extensions are `.pdf`, `.jpg`, `.jpeg`, `.png`, `.doc`, and `.docx`, up to 10 MB decoded size. File uploads require a Basic or Premium organization plan; Free and expired plans are rejected by the BitFinance API.

Bill and expense document downloads return a temporary signed URL with file metadata. The MCP server does not download the file to local disk; agents such as Hermes can use the returned URL directly before it expires.

`bitfinance_create_bill` creates a one-time bill when `frequency` and `installments` are omitted, an indefinite recurring series when only `frequency` is provided, and a fixed installment series when both are provided. Valid frequencies are `Daily`, `Weekly`, `Monthly`, and `Annually`. For a series, `dueDate` is the first occurrence date and `amountDue` is the amount of each occurrence. Generated bill responses expose `billSeriesId`, `occurrenceNumber`, `totalOccurrences`, `billSeriesType`, and, where available, `billSeriesIsActive`.

Updating or deleting a generated bill affects only that occurrence. Use `bitfinance_stop_bill_series` to prevent future occurrences; it also deletes unpaid occurrences due after today, while past, current, and paid occurrences are preserved.

Bills and expenses accept optional notes up to 2,000 characters. Expenses also accept `Cash`, `CreditCard`, `DebitCard`, `Pix`, `BankTransfer`, `Boleto`, or `Other` as a payment method. Both `bitfinance_list_bills` (with optional `type`: `OneTime`, `Recurring`, `Installment`) and `bitfinance_list_expenses` return aggregate summary totals across all matching records. On update, omit notes or payment method to preserve it, or pass an empty string to clear it.

`bitfinance_get_dashboard_summary` and `bitfinance_get_spending_report` provide aggregate budget, monthly trend, and category breakdowns without paginating raw records. `bitfinance_get_budget` returns `configured: false` when no budget is configured yet, and `bitfinance_upsert_budget` requires both `ReadWrite` API key access and an `Owner` or `Admin` role in the organization.

## Example agent interactions

Once the MCP client has connected to this server, an agent can call the tools directly or choose them while responding to natural-language requests.

Examples:

```text
Show me the organizations I can access.
```

Expected tool call:

```json
{
  "tool": "bitfinance_list_organizations",
  "arguments": {}
}
```

```text
Show my upcoming bills.
```

Expected tool call:

```json
{
  "tool": "bitfinance_get_upcoming_bills",
  "arguments": {}
}
```

```text
List expenses from May 1 to May 31, 2026.
```

Expected tool call:

```json
{
  "tool": "bitfinance_list_expenses",
  "arguments": {
    "page": 1,
    "pageSize": 20,
    "from": "2026-05-01T00:00:00Z",
    "to": "2026-05-31T23:59:59Z"
  }
}
```

```text
Create a paid food expense for 42.50 called Lunch today.
```

Expected tool call:

```json
{
  "tool": "bitfinance_create_expense",
  "arguments": {
    "description": "Lunch",
    "category": "Food",
    "amount": 42.50,
    "status": "Paid",
    "occurredAt": "2026-05-16T12:00:00Z"
  }
}
```

```text
Create an upcoming utilities bill for 120 due on June 10.
```

Expected tool call:

```json
{
  "tool": "bitfinance_create_bill",
  "arguments": {
    "description": "Utilities",
    "category": "Utilities",
    "status": "Upcoming",
    "dueDate": "2026-06-10",
    "amountDue": 120.00
  }
}
```

```text
Create a monthly recurring rent bill for 1500 starting July 1.
```

Expected tool call:

```json
{
  "tool": "bitfinance_create_bill",
  "arguments": {
    "description": "Rent",
    "category": "Housing",
    "status": "Upcoming",
    "dueDate": "2026-07-01",
    "amountDue": 1500.00,
    "frequency": "Monthly"
  }
}
```

```text
Create a 10-installment monthly bill of 250 starting July 15.
```

Expected tool call:

```json
{
  "tool": "bitfinance_create_bill",
  "arguments": {
    "description": "Purchase installments",
    "category": "Debt",
    "status": "Upcoming",
    "dueDate": "2026-07-15",
    "amountDue": 250.00,
    "frequency": "Monthly",
    "installments": 10
  }
}
```

```text
Stop future bills in a recurring series.
```

Expected tool call:

```json
{
  "tool": "bitfinance_stop_bill_series",
  "arguments": {
    "seriesId": "00000000-0000-0000-0000-000000000000"
  }
}
```

```text
List overdue bills from May with "internet" in the description.
```

Expected tool call:

```json
{
  "tool": "bitfinance_list_bills",
  "arguments": {
    "page": 1,
    "pageSize": 100,
    "from": "2026-05-01T00:00:00Z",
    "to": "2026-05-31T23:59:59Z",
    "status": "Overdue",
    "description": "internet"
  }
}
```

```text
Mark a bill as paid.
```

Expected tool call:

```json
{
  "tool": "bitfinance_update_bill",
  "arguments": {
    "billId": "00000000-0000-0000-0000-000000000000",
    "description": "Utilities",
    "category": "Utilities",
    "status": "Paid",
    "dueDate": "2026-06-10",
    "amountDue": 120.00,
    "paymentDate": "2026-06-04T12:00:00Z",
    "amountPaid": 120.00
  }
}
```

```text
Upload a receipt to a bill.
```

Expected tool call:

```json
{
  "tool": "bitfinance_upload_bill_document",
  "arguments": {
    "billId": "00000000-0000-0000-0000-000000000000",
    "fileName": "receipt.pdf",
    "base64Content": "JVBERi0x...",
    "fileCategory": "Receipt",
    "contentType": "application/pdf"
  }
}
```

```text
Get a download URL for a bill document.
```

Expected tool call:

```json
{
  "tool": "bitfinance_get_bill_document_download_url",
  "arguments": {
    "billId": "00000000-0000-0000-0000-000000000000",
    "documentId": "11111111-1111-1111-1111-111111111111"
  }
}
```

```text
Upload a receipt image to an expense.
```

Expected tool call:

```json
{
  "tool": "bitfinance_upload_expense_document",
  "arguments": {
    "expenseId": "00000000-0000-0000-0000-000000000000",
    "fileName": "receipt.png",
    "base64Content": "iVBORw0KGgo...",
    "fileCategory": "Receipt",
    "contentType": "image/png"
  }
}
```

Organization-scoped tools can omit `organizationId` when the API key has a single organization. Otherwise the agent must pass it; `bitfinance_list_organizations` lists the key's organizations.
