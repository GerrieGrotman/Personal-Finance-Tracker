using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace FinanceApp.Mcp.Tests;

public sealed class McpHttpTests : IClassFixture<McpAppFactory>, IClassFixture<McpUnconfiguredFactory>
{
    private readonly McpAppFactory _configured;
    private readonly McpUnconfiguredFactory _unconfigured;

    public McpHttpTests(McpAppFactory configured, McpUnconfiguredFactory unconfigured)
    {
        _configured = configured;
        _unconfigured = unconfigured;
    }

    [Fact]
    public async Task Http_initialize_ping_list_and_call_work_with_the_bearer_token()
    {
        using var client = _configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", McpAppFactory.Token);

        var initialize = await Post(client, """{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26"}}""");
        Assert.Equal(HttpStatusCode.OK, initialize.StatusCode);
        using var initDoc = JsonDocument.Parse(await initialize.Content.ReadAsStringAsync());
        Assert.Equal("2025-03-26", initDoc.RootElement.GetProperty("result").GetProperty("protocolVersion").GetString());

        var ping = await Post(client, """{"jsonrpc":"2.0","id":2,"method":"ping"}""");
        Assert.Equal(HttpStatusCode.OK, ping.StatusCode);

        var list = await Post(client, """{"jsonrpc":"2.0","id":3,"method":"tools/list"}""");
        using var listDoc = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        Assert.True(listDoc.RootElement.GetProperty("result").GetProperty("tools").GetArrayLength() >= 13);

        var add = await Post(client, """{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"add_account","arguments":{"displayName":"Owner cheque","institution":"Example Bank","type":"cheque","accountNumber":"****1001"}}}""");
        using var addDoc = JsonDocument.Parse(await add.Content.ReadAsStringAsync());
        Assert.False(addDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());

        var accounts = await Post(client, """{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"list_accounts","arguments":{}}}""");
        using var accountsDoc = JsonDocument.Parse(await accounts.Content.ReadAsStringAsync());
        Assert.Contains("Owner cheque", accountsDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString(), StringComparison.Ordinal);

        var category = await Post(client, """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"create_accounting_account","arguments":{"name":"Groceries"}}}""");
        using var categoryDoc = JsonDocument.Parse(await category.Content.ReadAsStringAsync());
        Assert.False(categoryDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());
    }

    [Fact]
    public async Task Http_rejects_missing_token_and_get()
    {
        using var client = _configured.CreateClient();
        var missing = await Post(client, """{"jsonrpc":"2.0","id":1,"method":"ping"}""");
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", McpAppFactory.Token);
        var get = await client.GetAsync("/api/mcp");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, get.StatusCode);
    }

    [Fact]
    public async Task Http_fails_closed_when_the_token_is_not_configured()
    {
        using var client = _unconfigured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", McpAppFactory.Token);
        var response = await Post(client, """{"jsonrpc":"2.0","id":1,"method":"ping"}""");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    private static Task<HttpResponseMessage> Post(HttpClient client, string json) =>
        client.PostAsync("/api/mcp", new StringContent(json, Encoding.UTF8, "application/json"));
}

public class McpAppFactory : WebApplicationFactory<Program>
{
    public const string Token = "mcp-http-test-token";
    private readonly string _root = Path.Combine(Path.GetTempPath(), "mcp-http-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        Directory.CreateDirectory(_root);
        builder.UseEnvironment("Development");
        builder.UseSetting("Mcp:ApiToken", Token);
        builder.UseSetting("Database:EnsureCreated", "true");
        builder.UseSetting("Identity:SeedSampleUsers", "true");
        builder.UseSetting("Auth:Mode", "Stub");
        builder.UseSetting("ConnectionStrings:Ledger", "Data Source=" + Path.Combine(_root, "ledger.db"));
        builder.UseSetting("ConnectionStrings:Categorisation", "Data Source=" + Path.Combine(_root, "categorisation.db"));
        builder.UseSetting("ConnectionStrings:Identity", "Data Source=" + Path.Combine(_root, "identity.db"));
        builder.UseSetting("ConnectionStrings:Documents", "Data Source=" + Path.Combine(_root, "documents.db"));
        builder.UseSetting("Documents:FileStore", "Memory");
    }
}

public sealed class McpUnconfiguredFactory : McpAppFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Mcp:ApiToken", "");
    }
}
