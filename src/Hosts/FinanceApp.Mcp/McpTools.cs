using System.Text.Json;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;

namespace FinanceApp.Mcp;

internal static class McpTools
{
    public static readonly IReadOnlyList<McpTool> All =
    [
        Tool("list_accounts", "List visible accounts with owner, current balance, earliest opening and statement gaps.", [], [], true),
        Tool("list_cards", "List cards linked to visible accounts. Numbers stay masked.",
            [("accountId", "string", "Optional account id.")], [], true),
        Tool("list_statements", "List imported statements, closing balances and whether the original file is stored.",
            [("accountId", "string", "Optional account id.")], [], true),
        Tool("list_transactions", "List transactions with allocations and work notes.",
            [
                ("accountId", "string", "Optional account id."),
                ("from", "string", "Optional start date yyyy-MM-dd."),
                ("to", "string", "Optional end date yyyy-MM-dd."),
                ("text", "string", "Optional description search."),
                ("categoryId", "string", "Optional accounting account id."),
                ("unallocatedOnly", "boolean", "When true, only rows that still have an unallocated remainder.")
            ], [], true),
        Tool("list_triage", "List unallocated and partially allocated transactions, including staff payments under 100%.", [], [], true),
        Tool("get_net_balance", "Household and per-account net balance for a date range.",
            [("from", "string", "Start date yyyy-MM-dd."), ("to", "string", "End date yyyy-MM-dd.")], ["from", "to"], true),
        Tool("get_monthly_summary", "Monthly spending by accounting account and card, plus interest per account.",
            [("from", "string", "Optional start date yyyy-MM-dd. Defaults to 1 March of the current year."), ("to", "string", "Optional end date yyyy-MM-dd. Defaults to the end of that tax year.")], [], true),
        Tool("list_accounting_accounts", "Chart of accounts with tax and capital-gains tags.", [], [], true),
        Tool("get_cgt_proof", "CGT property improvements summary with date, supplier, positive cost, category, work note and slip links. taxYear is the February ending year: 2026 is 2025-03-01 to 2026-02-28. Set includeWorkbookBase64 to also return the xlsx.",
            [("taxYear", "integer", "South African tax year ending in February of this year. 2026 is 2025-03-01 to 2026-02-28. 2027 is 2026-03-01 to 2027-02-28."), ("includeWorkbookBase64", "boolean", "When true, also return the xlsx as base64. Default false.")], ["taxYear"], true),
        Tool("add_account", "Add a bank account owned by the household owner. type is cheque, credit card, savings, home loan, vehicle finance, investment or RA, or cash.",
            [
                ("displayName", "string", "Display name."),
                ("institution", "string", "Institution."),
                ("type", "string", "Account type: cheque, credit card, savings, home loan, vehicle finance, investment or RA, or cash."),
                ("accountNumber", "string", "Full or masked account number."),
                ("openingBalance", "number", "Optional opening balance."),
                ("openingDate", "string", "Optional opening date yyyy-MM-dd."),
                ("owner", "string", "Optional owner user id. Must be the authenticated owner.")
            ], ["displayName", "institution", "type", "accountNumber"], false),
        Tool("add_card", "Link a card to an account.",
            [
                ("accountId", "string", "Account id."),
                ("last4", "string", "Last four digits, or a full card number."),
                ("label", "string", "Card label.")
            ], ["accountId", "last4", "label"], false),
        Tool("allocate_transaction", "Allocate or split a transaction across accounting accounts.",
            [
                ("transactionId", "string", "Transaction id."),
                ("staffPayment", "boolean", "Mark as a staff payment."),
                ("workNote", "string", "Optional overall work note."),
                ("lines", "array", "Split lines with chartId and amount or percentage, plus optional note.")
            ], ["transactionId", "lines"], false),
        Tool("create_accounting_account", "Add an accounting account to the chart. group is Household, Farm running costs, Farm equipment, Farm property improvements, Home improvements, Income, Tax, Employee retirement, Transfers and savings, or Unallocated. bucket is farm, tax, employee-ra, capital-gain, or blank.",
            [
                ("name", "string", "Account name."),
                ("bucket", "string", "Optional bucket: farm, tax, employee-ra, capital-gain, or blank."),
                ("group", "string", "Optional group: Household, Farm running costs, Farm equipment, Farm property improvements, Home improvements, Income, Tax, Employee retirement, Transfers and savings, or Unallocated.")
            ], ["name"], false),
        Tool("import_statement", "Import one bank statement. Amounts are signed ZAR: negative for outflows and charges, positive for inflows and credits. Re-running the same account and statement number, or the same transaction fingerprint, does not duplicate rows. Pass fileBase64 to store a new file, or existingFile to link a Drive PDF already stored.",
            [
                ("accountId", "string", "Account id."),
                ("statementNumber", "integer", "Statement number."),
                ("periodFrom", "string", "Period start yyyy-MM-dd."),
                ("periodTo", "string", "Period end yyyy-MM-dd. Used as the closing date."),
                ("openingBalance", "number", "Optional opening balance."),
                ("closingBalance", "number", "Optional closing balance."),
                ("source", "string", "Optional source label, for example master-import."),
                ("fileBase64", "string", "Optional original file bytes as base64."),
                ("fileName", "string", "Optional file name when fileBase64 is set."),
                ("contentType", "string", "Optional content type when fileBase64 is set."),
                ("existingFile", "object", "Optional existing Drive file: provider, fileId, fileName, contentType, sizeBytes, and optional sha256."),
                ("transactions", "array", "Statement rows. amount is signed: negative outflow, positive inflow.")
            ], ["accountId", "transactions"], false),
        Tool("import_rules", "Bulk-import categorisation rules. Duplicates of the same pattern and accounting account are skipped.",
            [("rules", "array", "Rules with pattern, accountingAccountId or categoryName, optional matchType and priority.")], ["rules"], false),
        Tool("import_slip_reference", "Bulk-import slip or tax document metadata and external links. Idempotent by link, path, or date plus supplier, amount and file name.",
            [("slips", "array", "Slip references with date, supplier, amount, bucket capital-gain, tax or other, and optional link, path, card, file name, notes and transaction id.")], ["slips"], false)
    ];

    public static async Task<(bool Ok, object Payload)> CallAsync(
        string name,
        JsonElement arguments,
        IEnumerable<IEndpoint> endpoints,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        try
        {
            return name switch
            {
                "list_accounts" => await Ok(endpoints, "GET", "/accounts", null, null, null, cancellationToken),
                "list_cards" => await Ok(endpoints, "GET", "/cards", Query(("accountId", Text(arguments, "accountId"))), null, null, cancellationToken),
                "list_statements" => await Ok(endpoints, "GET", "/statements", Query(("accountId", Text(arguments, "accountId"))), null, null, cancellationToken),
                "list_transactions" => await ListTransactions(arguments, endpoints, cancellationToken),
                "list_triage" => await Ok(endpoints, "GET", "/triage", null, null, null, cancellationToken),
                "get_net_balance" => await Ok(endpoints, "GET", "/reports/net-balance", Query(("from", Text(arguments, "from")), ("to", Text(arguments, "to"))), null, null, cancellationToken),
                "get_monthly_summary" => await Monthly(arguments, endpoints, cancellationToken),
                "list_accounting_accounts" => await Ok(endpoints, "GET", "/categories", null, null, null, cancellationToken),
                "get_cgt_proof" => await Ok(endpoints, "GET", "/reports/cgt-proof", Query(("taxYear", Text(arguments, "taxYear") ?? Number(arguments, "taxYear")), ("includeWorkbookBase64", Flag(arguments, "includeWorkbookBase64") ? "true" : null)), null, null, cancellationToken),
                "add_account" => await AddAccount(arguments, endpoints, ownerId, cancellationToken),
                "add_card" => await AddCard(arguments, endpoints, cancellationToken),
                "allocate_transaction" => await Allocate(arguments, endpoints, cancellationToken),
                "create_accounting_account" => await Ok(endpoints, "POST", "/categories", null, JsonSerializer.Serialize(new
                {
                    name = Text(arguments, "name"),
                    bucket = Text(arguments, "bucket"),
                    group = Text(arguments, "group")
                }), null, cancellationToken),
                "import_statement" => await ImportStatement(arguments, endpoints, cancellationToken),
                "import_rules" => await Ok(endpoints, "POST", "/rules/import", null, JsonSerializer.Serialize(new { rules = Array(arguments, "rules") }), null, cancellationToken),
                "import_slip_reference" or "import_slips" => await Ok(endpoints, "POST", "/slips/references", null, JsonSerializer.Serialize(new { slips = Array(arguments, "slips") }), null, cancellationToken),
                _ => (false, new { code = "Mcp.UnknownTool", message = "Unknown tool: " + name })
            };
        }
        catch (ArgumentException ex)
        {
            return (false, new { code = "Mcp.InvalidParams", message = Safe(ex.Message) });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (false, Failure(ex));
        }
    }

    internal static object Failure(Exception exception)
    {
        var root = exception;
        while (root.InnerException is not null && root is System.Reflection.TargetInvocationException or AggregateException)
        {
            root = root.InnerException;
        }

        return new { code = "Mcp.ToolFailed", exception = root.GetType().Name, message = Safe(root.Message) };
    }

    internal static string Safe(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return "";
        }

        var text = message.ReplaceLineEndings(" ").Trim();
        text = System.Text.RegularExpressions.Regex.Replace(
            text,
            @"(?i)\b(password|pwd|accountkey|sharedaccesssignature|sig|secret|token|connectionstring)\s*=\s*[^;\s]+",
            "$1=***");
        return text.Length <= 200 ? text : text[..200] + "…";
    }

    private static async Task<(bool Ok, object Payload)> ImportStatement(
        JsonElement arguments,
        IEnumerable<IEndpoint> endpoints,
        CancellationToken cancellationToken)
    {
        var accountId = Text(arguments, "accountId");
        var imported = await Call(endpoints, "POST", "/statements", null, JsonSerializer.Serialize(new
        {
            accountId,
            statementNumber = Int(arguments, "statementNumber"),
            periodFrom = Text(arguments, "periodFrom"),
            periodTo = Text(arguments, "periodTo"),
            closingDate = Text(arguments, "periodTo"),
            openingBalance = Decimal(arguments, "openingBalance"),
            closingBalance = Decimal(arguments, "closingBalance"),
            source = Text(arguments, "source"),
            fileBase64 = Text(arguments, "fileBase64"),
            fileName = Text(arguments, "fileName"),
            contentType = Text(arguments, "contentType"),
            existingFile = Object(arguments, "existingFile"),
            transactions = Array(arguments, "transactions")
        }), null, cancellationToken);
        if (imported.Status >= 400)
        {
            return Fail(imported);
        }

        var body = JsonSerializer.SerializeToElement(imported.Body, Json);
        var accounts = await Call(endpoints, "GET", "/accounts", null, null, null, cancellationToken);
        var gaps = await Call(endpoints, "GET", "/statement-gaps", Query(("accountId", accountId)), null, null, cancellationToken);
        decimal? currentBalance = null;
        if (accounts.Status < 400 && accounts.Body is not null && Guid.TryParse(accountId, out var id))
        {
            foreach (var row in JsonSerializer.SerializeToElement(accounts.Body, Json).EnumerateArray())
            {
                if (row.TryGetProperty("accountId", out var rowId) && rowId.GetGuid() == id && row.TryGetProperty("currentBalance", out var balance) && balance.ValueKind == JsonValueKind.Number)
                {
                    currentBalance = balance.GetDecimal();
                }
            }
        }

        return (true, new
        {
            statementId = body.TryGetProperty("statementId", out var statementId) ? statementId : default,
            importedCount = body.TryGetProperty("added", out var added) ? added.GetInt32() : 0,
            skippedDuplicateCount = body.TryGetProperty("alreadyThere", out var skipped) ? skipped.GetInt32() : 0,
            allocatedCount = body.TryGetProperty("allocatedCount", out var allocated) ? allocated.GetInt32() : 0,
            currentBalance,
            gaps = gaps.Status < 400 ? gaps.Body : System.Array.Empty<object>()
        });
    }

    private static async Task<(bool Ok, object Payload)> ListTransactions(
        JsonElement arguments,
        IEnumerable<IEndpoint> endpoints,
        CancellationToken cancellationToken)
    {
        var listed = await Call(endpoints, "GET", "/transactions", Query(
            ("accountId", Text(arguments, "accountId")),
            ("from", Text(arguments, "from")),
            ("to", Text(arguments, "to")),
            ("text", Text(arguments, "text"))), null, null, cancellationToken);
        if (listed.Status >= 400)
        {
            return Fail(listed);
        }

        var rows = JsonSerializer.SerializeToElement(listed.Body, Json);
        var details = new List<JsonElement>();
        foreach (var row in rows.EnumerateArray())
        {
            var id = row.GetProperty("transactionId").GetGuid();
            var detail = await Call(endpoints, "GET", "/transactions/{transactionId}", null, null, new Dictionary<string, string> { ["transactionId"] = id.ToString() }, cancellationToken);
            var item = detail.Status < 400 && detail.Body is not null
                ? JsonSerializer.SerializeToElement(detail.Body, Json)
                : row;
            if (arguments.TryGetProperty("categoryId", out var category) && category.ValueKind == JsonValueKind.String
                && Guid.TryParse(category.GetString(), out var categoryId))
            {
                var rowCategory = item.TryGetProperty("categoryId", out var value) && value.ValueKind == JsonValueKind.String
                    ? value.GetGuid()
                    : Guid.Empty;
                if (rowCategory != categoryId)
                {
                    continue;
                }
            }

            if (Flag(arguments, "unallocatedOnly"))
            {
                var remaining = item.TryGetProperty("remainingPercent", out var remain) ? remain.GetDecimal() : 0;
                if (remaining <= 0)
                {
                    continue;
                }
            }

            details.Add(item);
        }

        return (true, details);
    }

    private static async Task<(bool Ok, object Payload)> Monthly(
        JsonElement arguments,
        IEnumerable<IEndpoint> endpoints,
        CancellationToken cancellationToken)
    {
        var query = Query(("from", Text(arguments, "from")), ("to", Text(arguments, "to")));
        var spending = await Call(endpoints, "GET", "/reports/spending", query, null, null, cancellationToken);
        if (spending.Status >= 400)
        {
            return Fail(spending);
        }

        var interest = await Call(endpoints, "GET", "/reports/interest", query, null, null, cancellationToken);
        if (interest.Status >= 400)
        {
            return Fail(interest);
        }

        return (true, new { spending = spending.Body, interest = interest.Body });
    }

    private static async Task<(bool Ok, object Payload)> AddAccount(
        JsonElement arguments,
        IEnumerable<IEndpoint> endpoints,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        var owner = Text(arguments, "owner");
        if (!string.IsNullOrWhiteSpace(owner) && (!Guid.TryParse(owner, out var ownerGuid) || ownerGuid != ownerId))
        {
            return (false, new { code = "Mcp.OwnerMismatch", message = "Accounts can only be added for the authenticated owner." });
        }

        var number = Text(arguments, "accountNumber") ?? Text(arguments, "maskedNumber");
        return await Ok(endpoints, "POST", "/accounts", null, JsonSerializer.Serialize(new
        {
            displayName = Text(arguments, "displayName"),
            institution = Text(arguments, "institution"),
            type = Text(arguments, "type"),
            maskedNumber = number,
            openingBalance = Decimal(arguments, "openingBalance"),
            openingDate = Text(arguments, "openingDate")
        }), null, cancellationToken);
    }

    private static async Task<(bool Ok, object Payload)> AddCard(
        JsonElement arguments,
        IEnumerable<IEndpoint> endpoints,
        CancellationToken cancellationToken)
    {
        var last4 = Text(arguments, "last4") ?? "";
        if (last4.Length > 4)
        {
            last4 = last4[^4..];
        }

        return await Ok(endpoints, "POST", "/cards", null, JsonSerializer.Serialize(new
        {
            accountId = Text(arguments, "accountId"),
            last4,
            label = Text(arguments, "label")
        }), null, cancellationToken);
    }

    private static async Task<(bool Ok, object Payload)> Allocate(
        JsonElement arguments,
        IEnumerable<IEndpoint> endpoints,
        CancellationToken cancellationToken)
    {
        if (!arguments.TryGetProperty("lines", out var lines) || lines.ValueKind != JsonValueKind.Array)
        {
            throw new ArgumentException("lines is required.");
        }

        return await Ok(endpoints, "POST", "/transactions/split", null, JsonSerializer.Serialize(new
        {
            transactionId = Text(arguments, "transactionId"),
            staffPayment = Flag(arguments, "staffPayment"),
            workNote = Text(arguments, "workNote"),
            lines
        }), null, cancellationToken);
    }

    private static async Task<(bool Ok, object Payload)> Ok(
        IEnumerable<IEndpoint> endpoints,
        string method,
        string template,
        Dictionary<string, string>? query,
        string? body,
        Dictionary<string, string>? route,
        CancellationToken cancellationToken)
    {
        var result = await Call(endpoints, method, template, query, body, route, cancellationToken);
        return result.Status >= 400 ? Fail(result) : (true, result.Body ?? new { });
    }

    private static (bool Ok, object Payload) Fail(EndpointResult result) =>
        (false, result.Body ?? new { code = "Mcp.ToolFailed", message = "The tool call failed." });

    private static async Task<EndpointResult> Call(
        IEnumerable<IEndpoint> endpoints,
        string method,
        string template,
        Dictionary<string, string>? query,
        string? body,
        Dictionary<string, string>? route,
        CancellationToken cancellationToken)
    {
        var endpoint = endpoints.Single(candidate =>
            string.Equals(candidate.Route.Method, method, StringComparison.OrdinalIgnoreCase)
            && candidate.Route.Template == template);
        return await endpoint.Handle(
            new EndpointRequest
            {
                Body = body,
                Query = query ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase),
                Route = route ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            },
            cancellationToken);
    }

    private static Dictionary<string, string> Query(params (string Key, string? Value)[] pairs)
    {
        var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in pairs)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                query[key] = value;
            }
        }

        return query;
    }

    private static string? Text(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind is JsonValueKind.String or JsonValueKind.Number
            ? value.ToString()
            : null;

    private static string? Number(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetRawText()
            : null;

    private static int? Int(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number)
            ? number
            : null;

    private static decimal? Decimal(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDecimal()
            : null;

    private static bool Flag(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    private static JsonElement? Array(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value
            : null;

    private static JsonElement? Object(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Object
            ? value
            : null;

    private static McpTool Tool(string name, string description, (string Name, string Type, string Description)[] properties, string[] required, bool readOnly) =>
        new(name, description, properties, required, readOnly);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

internal sealed record McpTool(
    string Name,
    string Description,
    (string Name, string Type, string Description)[] Properties,
    string[] Required,
    bool ReadOnly);
