using System.Text.Json;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;

namespace FinanceApp.Mcp;

internal static class McpTools
{
    public static readonly IReadOnlyList<McpTool> All =
    [
        Tool("list_accounts", "List visible accounts with owner, current balance, earliest opening and statement gaps.", [], []),
        Tool("list_cards", "List cards linked to visible accounts. Numbers stay masked.",
            [("accountId", "string", "Optional account id.")], []),
        Tool("list_statements", "List imported statements, closing balances and whether the original file is stored.",
            [("accountId", "string", "Optional account id.")], []),
        Tool("list_transactions", "List transactions with allocations and work notes.",
            [
                ("accountId", "string", "Optional account id."),
                ("from", "string", "Optional start date yyyy-MM-dd."),
                ("to", "string", "Optional end date yyyy-MM-dd."),
                ("text", "string", "Optional description search."),
                ("categoryId", "string", "Optional accounting account id."),
                ("unallocatedOnly", "boolean", "When true, only rows that still have an unallocated remainder.")
            ], []),
        Tool("list_triage", "List unallocated and partially allocated transactions, including staff payments under 100%.", [], []),
        Tool("get_net_balance", "Household and per-account net balance for a date range.",
            [("from", "string", "Start date yyyy-MM-dd."), ("to", "string", "End date yyyy-MM-dd.")], ["from", "to"]),
        Tool("get_monthly_summary", "Monthly spending by accounting account and card, plus interest per account.",
            [("from", "string", "Start date yyyy-MM-dd."), ("to", "string", "End date yyyy-MM-dd.")], ["from", "to"]),
        Tool("list_accounting_accounts", "Chart of accounts with tax and capital-gains tags.", [], []),
        Tool("get_cgt_proof", "CGT property improvements summary, including work notes.",
            [("taxYear", "integer", "Tax year start, for example 2026 for 2026/27.")], ["taxYear"]),
        Tool("add_account", "Add a bank account owned by the household owner.",
            [
                ("displayName", "string", "Display name."),
                ("institution", "string", "Institution."),
                ("type", "string", "Account type, for example cheque."),
                ("accountNumber", "string", "Full or masked account number."),
                ("openingBalance", "number", "Optional opening balance."),
                ("openingDate", "string", "Optional opening date yyyy-MM-dd."),
                ("owner", "string", "Optional owner user id. Must be the authenticated owner.")
            ], ["displayName", "institution", "type", "accountNumber"]),
        Tool("add_card", "Link a card to an account.",
            [
                ("accountId", "string", "Account id."),
                ("last4", "string", "Last four digits, or a full card number."),
                ("label", "string", "Card label.")
            ], ["accountId", "last4", "label"]),
        Tool("allocate_transaction", "Allocate or split a transaction across accounting accounts.",
            [
                ("transactionId", "string", "Transaction id."),
                ("staffPayment", "boolean", "Mark as a staff payment."),
                ("workNote", "string", "Optional overall work note."),
                ("lines", "array", "Split lines with chartId and amount or percentage, plus optional note.")
            ], ["transactionId", "lines"]),
        Tool("create_accounting_account", "Add an accounting account to the chart.",
            [
                ("name", "string", "Account name."),
                ("bucket", "string", "Optional bucket such as farm, tax, employee-ra or capital-gain."),
                ("group", "string", "Optional group name.")
            ], ["name"])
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
                "get_cgt_proof" => await Ok(endpoints, "GET", "/reports/presets/{preset}", Query(("taxYear", Text(arguments, "taxYear") ?? Number(arguments, "taxYear"))), null, new Dictionary<string, string> { ["preset"] = "cgt" }, cancellationToken),
                "add_account" => await AddAccount(arguments, endpoints, ownerId, cancellationToken),
                "add_card" => await AddCard(arguments, endpoints, cancellationToken),
                "allocate_transaction" => await Allocate(arguments, endpoints, cancellationToken),
                "create_accounting_account" => await Ok(endpoints, "POST", "/categories", null, JsonSerializer.Serialize(new
                {
                    name = Text(arguments, "name"),
                    bucket = Text(arguments, "bucket"),
                    group = Text(arguments, "group")
                }), null, cancellationToken),
                _ => (false, new { code = "Mcp.UnknownTool", message = "Unknown tool: " + name })
            };
        }
        catch (ArgumentException ex)
        {
            return (false, new { code = "Mcp.InvalidParams", message = ex.Message });
        }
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

    private static decimal? Decimal(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number
            ? value.GetDecimal()
            : null;

    private static bool Flag(JsonElement arguments, string name) =>
        arguments.ValueKind == JsonValueKind.Object && arguments.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

    private static McpTool Tool(string name, string description, (string Name, string Type, string Description)[] properties, string[] required) =>
        new(name, description, properties, required);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

internal sealed record McpTool(
    string Name,
    string Description,
    (string Name, string Type, string Description)[] Properties,
    string[] Required);
