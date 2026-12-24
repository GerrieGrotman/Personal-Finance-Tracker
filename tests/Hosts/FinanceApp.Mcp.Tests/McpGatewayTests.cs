using System.Text.Json;
using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Identity.Contracts;
using FinanceApp.Mcp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FinanceApp.Mcp.Tests;

public sealed class McpGatewayTests
{
    private const string Token = "mcp-test-token";

    [Fact]
    public async Task Initialize_returns_the_requested_protocol_and_server_info()
    {
        var gateway = Gateway();
        var result = await gateway.HandleAsync("POST", "Bearer " + Token, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05"}}""", CancellationToken.None);

        Assert.Equal(200, result.Status);
        using var document = JsonDocument.Parse(result.Body!);
        Assert.Equal("2024-11-05", document.RootElement.GetProperty("result").GetProperty("protocolVersion").GetString());
        Assert.Equal("personal-finance-tracker", document.RootElement.GetProperty("result").GetProperty("serverInfo").GetProperty("name").GetString());
        Assert.Equal("1.0.0", document.RootElement.GetProperty("result").GetProperty("serverInfo").GetProperty("version").GetString());
        Assert.True(document.RootElement.GetProperty("result").GetProperty("capabilities").TryGetProperty("tools", out _));
    }

    [Fact]
    public async Task Initialized_notification_returns_accepted_with_an_empty_body()
    {
        var result = await Gateway().HandleAsync("POST", "Bearer " + Token, """{"jsonrpc":"2.0","method":"notifications/initialized"}""", CancellationToken.None);
        Assert.Equal(202, result.Status);
        Assert.True(string.IsNullOrEmpty(result.Body));
    }

    [Fact]
    public async Task Ping_returns_an_empty_result()
    {
        var result = await Gateway().HandleAsync("POST", "Bearer " + Token, """{"jsonrpc":"2.0","id":"p","method":"ping"}""", CancellationToken.None);
        using var document = JsonDocument.Parse(result.Body!);
        Assert.Equal(JsonValueKind.Object, document.RootElement.GetProperty("result").ValueKind);
        Assert.Empty(document.RootElement.GetProperty("result").EnumerateObject());
    }

    [Fact]
    public async Task Tools_list_returns_named_tools_with_object_schemas()
    {
        var result = await Gateway().HandleAsync("POST", "Bearer " + Token, """{"jsonrpc":"2.0","id":2,"method":"tools/list"}""", CancellationToken.None);
        using var document = JsonDocument.Parse(result.Body!);
        var tools = document.RootElement.GetProperty("result").GetProperty("tools");
        Assert.Contains(tools.EnumerateArray(), tool => tool.GetProperty("name").GetString() == "list_accounts");
        Assert.Contains(tools.EnumerateArray(), tool => tool.GetProperty("name").GetString() == "allocate_transaction");
        foreach (var tool in tools.EnumerateArray())
        {
            var schema = tool.GetProperty("inputSchema");
            Assert.Equal("object", schema.GetProperty("type").GetString());
            Assert.Equal(JsonValueKind.Object, schema.GetProperty("properties").ValueKind);
            Assert.Equal(JsonValueKind.Array, schema.GetProperty("required").ValueKind);
        }
    }

    [Fact]
    public async Task Tools_call_returns_endpoint_json_as_text()
    {
        var result = await Gateway().HandleAsync("POST", "Bearer " + Token, """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"list_accounts","arguments":{}}}""", CancellationToken.None);
        using var document = JsonDocument.Parse(result.Body!);
        var payload = document.RootElement.GetProperty("result");
        Assert.False(payload.GetProperty("isError").GetBoolean());
        Assert.Contains("Owner cheque", payload.GetProperty("content")[0].GetProperty("text").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Missing_or_invalid_bearer_token_is_unauthorized()
    {
        var missing = await Gateway().HandleAsync("POST", null, """{"jsonrpc":"2.0","id":1,"method":"ping"}""", CancellationToken.None);
        var wrong = await Gateway().HandleAsync("POST", "Bearer other-token", """{"jsonrpc":"2.0","id":1,"method":"ping"}""", CancellationToken.None);
        Assert.Equal(401, missing.Status);
        Assert.Equal(401, wrong.Status);
    }

    [Fact]
    public async Task An_unset_token_fails_closed()
    {
        var result = await Gateway(token: "").HandleAsync("POST", "Bearer " + Token, """{"jsonrpc":"2.0","id":1,"method":"ping"}""", CancellationToken.None);
        Assert.Equal(503, result.Status);
        Assert.Contains("Mcp.NotConfigured", result.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_methods_and_tools_are_rejected()
    {
        var method = await Gateway().HandleAsync("POST", "Bearer " + Token, """{"jsonrpc":"2.0","id":1,"method":"nope"}""", CancellationToken.None);
        using var methodDoc = JsonDocument.Parse(method.Body!);
        Assert.Equal(-32601, methodDoc.RootElement.GetProperty("error").GetProperty("code").GetInt32());

        var tool = await Gateway().HandleAsync("POST", "Bearer " + Token, """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"nope","arguments":{}}}""", CancellationToken.None);
        using var toolDoc = JsonDocument.Parse(tool.Body!);
        Assert.True(toolDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());

        var parse = await Gateway().HandleAsync("POST", "Bearer " + Token, "{", CancellationToken.None);
        using var parseDoc = JsonDocument.Parse(parse.Body!);
        Assert.Equal(-32700, parseDoc.RootElement.GetProperty("error").GetProperty("code").GetInt32());
    }

    [Fact]
    public async Task Get_is_method_not_allowed()
    {
        var result = await Gateway().HandleAsync("GET", "Bearer " + Token, null, CancellationToken.None);
        Assert.Equal(405, result.Status);
    }

    private static McpGateway Gateway(string token = Token)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Mcp:ApiToken"] = token
        }).Build();
        return new McpGateway(
            configuration,
            new FixedOwner(),
            new FixedUser(),
            new FixedCorrelation(),
            [new ListAccountsStub()],
            NullLogger<McpGateway>.Instance);
    }

    private sealed class FixedOwner : IHouseholdOwner
    {
        public Task<HouseholdOwner?> FindAsync(string? subjectOverride, CancellationToken cancellationToken) =>
            Task.FromResult<HouseholdOwner?>(new HouseholdOwner(Guid.Parse("11111111-1111-1111-1111-111111111111"), true));
    }

    private sealed class FixedUser : IRequestUserSource
    {
        public void Set(Guid userId, bool isAppOwner)
        {
        }
    }

    private sealed class FixedCorrelation : ICorrelationContext
    {
        public Guid Current { get; private set; }
        public void Set(Guid correlationId) => Current = correlationId;
    }

    private sealed class ListAccountsStub : IEndpoint
    {
        public EndpointRoute Route => EndpointRoute.Get("/accounts");

        public Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(EndpointResult.Ok(new[] { new { displayName = "Owner cheque" } }));
    }
}
