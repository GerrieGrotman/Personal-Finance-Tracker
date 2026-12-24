using System.Text.Json;
using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Identity.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FinanceApp.Mcp;

public sealed class McpGateway(
    IConfiguration configuration,
    IHouseholdOwner owners,
    IRequestUserSource users,
    ICorrelationContext correlation,
    IEnumerable<IEndpoint> endpoints,
    ILogger<McpGateway> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> Protocols = new(StringComparer.Ordinal) { "2025-03-26", "2024-11-05" };

    public async Task<McpHttpResult> HandleAsync(string method, string? authorization, string? body, CancellationToken cancellationToken)
    {
        if (!string.Equals(method, "POST", StringComparison.OrdinalIgnoreCase))
        {
            return new McpHttpResult(405, """{"code":"Mcp.MethodNotAllowed","message":"POST is required."}""");
        }

        var configured = configuration["Mcp:ApiToken"];
        if (string.IsNullOrWhiteSpace(configured))
        {
            return new McpHttpResult(503, """{"code":"Mcp.NotConfigured","message":"Mcp:ApiToken is not configured."}""");
        }

        var presented = McpToken.Bearer(authorization);
        if (presented is null || !McpToken.Matches(configured, presented))
        {
            return new McpHttpResult(401, """{"code":"Mcp.Unauthorized","message":"Send Authorization: Bearer with the MCP token."}""");
        }

        var owner = await owners.FindAsync(configuration["Mcp:OwnerSubject"], cancellationToken);
        if (owner is null)
        {
            return new McpHttpResult(503, """{"code":"Mcp.OwnerMissing","message":"No household owner is on the allow-list."}""");
        }

        users.Set(owner.UserId, owner.IsAppOwner);
        correlation.Set(Guid.NewGuid());

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "" : body);
        }
        catch (JsonException)
        {
            return JsonRpcError(null, -32700, "Parse error");
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("jsonrpc", out var version)
                || version.GetString() != "2.0"
                || !root.TryGetProperty("method", out var methodName)
                || methodName.ValueKind != JsonValueKind.String)
            {
                return JsonRpcError(Id(root), -32600, "Invalid Request");
            }

            var rpcMethod = methodName.GetString() ?? "";
            var hasId = root.TryGetProperty("id", out var idElement) && idElement.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined;
            if (!hasId || rpcMethod.StartsWith("notifications/", StringComparison.Ordinal))
            {
                logger.LogInformation("MCP notification {Method}", rpcMethod);
                return new McpHttpResult(202, null);
            }

            logger.LogInformation("MCP method {Method}", rpcMethod);
            return rpcMethod switch
            {
                "initialize" => Initialize(idElement, root),
                "ping" => Result(idElement, new { }),
                "tools/list" => Result(idElement, new { tools = McpTools.All.Select(Describe).ToArray() }),
                "tools/call" => await CallTool(idElement, root, owner.UserId, cancellationToken),
                _ => JsonRpcError(idElement, -32601, "Method not found")
            };
        }
    }

    private McpHttpResult Initialize(JsonElement id, JsonElement root)
    {
        var requested = "2025-03-26";
        if (root.TryGetProperty("params", out var parameters)
            && parameters.ValueKind == JsonValueKind.Object
            && parameters.TryGetProperty("protocolVersion", out var version)
            && version.ValueKind == JsonValueKind.String
            && version.GetString() is { } value
            && Protocols.Contains(value))
        {
            requested = value;
        }

        return Result(id, new
        {
            protocolVersion = requested,
            capabilities = new { tools = new { } },
            serverInfo = new { name = "personal-finance-tracker", version = "1.0.0" }
        });
    }

    private async Task<McpHttpResult> CallTool(JsonElement id, JsonElement root, Guid ownerId, CancellationToken cancellationToken)
    {
        if (!root.TryGetProperty("params", out var parameters) || parameters.ValueKind != JsonValueKind.Object
            || !parameters.TryGetProperty("name", out var nameElement) || nameElement.ValueKind != JsonValueKind.String)
        {
            return JsonRpcError(id, -32602, "Invalid params");
        }

        var name = nameElement.GetString() ?? "";
        var arguments = parameters.TryGetProperty("arguments", out var args) && args.ValueKind == JsonValueKind.Object
            ? args
            : default;
        logger.LogInformation("MCP tool {Tool}", name);
        try
        {
            var (ok, payload) = await McpTools.CallAsync(name, arguments, endpoints, ownerId, cancellationToken);
            var text = JsonSerializer.Serialize(payload, Json);
            return Result(id, new
            {
                content = new[] { new { type = "text", text } },
                isError = !ok
            });
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "MCP tool {Tool} failed", name);
            var text = JsonSerializer.Serialize(McpTools.Failure(ex), Json);
            return Result(id, new
            {
                content = new[] { new { type = "text", text } },
                isError = true
            });
        }
    }

    private static object Describe(McpTool tool)
    {
        var properties = tool.Properties.ToDictionary(
            property => property.Name,
            property => (object)new { type = property.Type, description = property.Description });
        if (tool.Name == "allocate_transaction")
        {
            properties["lines"] = new
            {
                type = "array",
                description = "Split lines with chartId and amount or percentage, plus optional note.",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        chartId = new { type = "string" },
                        amount = new { type = "number" },
                        percentage = new { type = "number" },
                        note = new { type = "string" }
                    },
                    required = new[] { "chartId" }
                }
            };
        }

        if (tool.Name == "import_statement")
        {
            properties["existingFile"] = new
            {
                type = "object",
                description = "Existing Drive file metadata. Use this instead of fileBase64 to avoid uploading a duplicate.",
                properties = new
                {
                    provider = new { type = "string", description = "Drive" },
                    fileId = new { type = "string" },
                    fileName = new { type = "string" },
                    contentType = new { type = "string" },
                    sizeBytes = new { type = "integer" },
                    sha256 = new { type = "string" }
                },
                required = new[] { "provider", "fileId", "fileName", "contentType", "sizeBytes" }
            };
            properties["transactions"] = new
            {
                type = "array",
                description = "Statement rows. amount is signed ZAR: negative for outflows and charges, positive for inflows and credits.",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        date = new { type = "string", description = "yyyy-MM-dd" },
                        description = new { type = "string" },
                        amount = new { type = "number", description = "Signed ZAR amount. Negative is an outflow or charge. Positive is an inflow or credit." },
                        balance = new { type = "number", description = "Optional printed balance after the transaction." },
                        cardLast4 = new { type = "string" },
                        accountingAccountId = new { type = "string" },
                        categoryName = new { type = "string" },
                        capitalGains = new { type = "boolean" },
                        workNote = new { type = "string" },
                        transferLinkId = new { type = "string" }
                    },
                    required = new[] { "date", "description", "amount" }
                }
            };
        }

        if (tool.Name == "import_rules")
        {
            properties["rules"] = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        pattern = new { type = "string" },
                        accountingAccountId = new { type = "string" },
                        categoryName = new { type = "string" },
                        matchType = new { type = "string", description = "supplier or item. Default supplier." },
                        matchMode = new { type = "string", description = "contains, prefix, exact, or regex. Default contains." },
                        priority = new { type = "integer" }
                    },
                    required = new[] { "pattern" }
                }
            };
        }

        if (tool.Name is "import_slip_reference" or "import_slips")
        {
            properties["slips"] = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        date = new { type = "string", description = "Optional yyyy-MM-dd. Omit for an undated document." },
                        supplier = new { type = "string" },
                        amount = new { type = "number", description = "Optional. Defaults to 0 for certificates with no total." },
                        bucket = new { type = "string", description = "capital-gain, tax, or other" },
                        cardLast4 = new { type = "string" },
                        fileName = new { type = "string" },
                        link = new { type = "string", description = "External URL, for example a OneDrive link." },
                        externalPath = new { type = "string" },
                        notes = new { type = "string" },
                        transactionId = new { type = "string" }
                    },
                    required = new[] { "supplier" }
                }
            };
        }

        return new
        {
            name = tool.Name,
            description = tool.Description,
            annotations = new { readOnlyHint = tool.ReadOnly },
            inputSchema = new
            {
                type = "object",
                properties,
                required = tool.Required
            }
        };
    }

    private static McpHttpResult Result(JsonElement id, object result) =>
        new(200, JsonSerializer.Serialize(new { jsonrpc = "2.0", id = IdValue(id), result }, Json));

    private static McpHttpResult JsonRpcError(JsonElement? id, int code, string message) =>
        new(200, JsonSerializer.Serialize(new { jsonrpc = "2.0", id = id is { } value ? IdValue(value) : null, error = new { code, message } }, Json));

    private static JsonElement? Id(JsonElement root) =>
        root.ValueKind == JsonValueKind.Object && root.TryGetProperty("id", out var id) ? id : null;

    private static object? IdValue(JsonElement id) => id.ValueKind switch
    {
        JsonValueKind.Number when id.TryGetInt64(out var number) => number,
        JsonValueKind.String => id.GetString(),
        _ => null
    };
}
