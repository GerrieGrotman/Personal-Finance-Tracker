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
        var listed = listDoc.RootElement.GetProperty("result").GetProperty("tools").EnumerateArray().ToArray();
        Assert.Equal(16, listed.Length);
        string[] expected =
        [
            "list_accounts", "list_cards", "list_statements", "list_transactions", "list_triage",
            "get_net_balance", "get_monthly_summary", "list_accounting_accounts", "get_cgt_proof",
            "add_account", "add_card", "allocate_transaction", "create_accounting_account",
            "import_statement", "import_rules", "import_slip_reference"
        ];
        Assert.Equal(expected, listed.Select(tool => tool.GetProperty("name").GetString()).ToArray());
        foreach (var tool in listed)
        {
            Assert.Equal(JsonValueKind.Object, tool.GetProperty("annotations").ValueKind);
            Assert.True(tool.GetProperty("annotations").TryGetProperty("readOnlyHint", out var hint) && hint.ValueKind is JsonValueKind.True or JsonValueKind.False);
            AssertSchema(tool.GetProperty("inputSchema"));
        }

        Assert.True(listed.Single(tool => tool.GetProperty("name").GetString() == "list_triage").GetProperty("annotations").GetProperty("readOnlyHint").GetBoolean());
        Assert.False(listed.Single(tool => tool.GetProperty("name").GetString() == "add_account").GetProperty("annotations").GetProperty("readOnlyHint").GetBoolean());
        Assert.Contains("cheque", listed.Single(tool => tool.GetProperty("name").GetString() == "add_account").GetProperty("description").GetString(), StringComparison.Ordinal);
        var existing = listed.Single(tool => tool.GetProperty("name").GetString() == "import_statement")
            .GetProperty("inputSchema").GetProperty("properties").GetProperty("existingFile");
        Assert.DoesNotContain("sha256", existing.GetProperty("required").EnumerateArray().Select(item => item.GetString()));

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
    public async Task Empty_ledger_list_triage_and_monthly_summary_succeed()
    {
        using var client = _configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", McpAppFactory.Token);
        await Post(client, """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"add_account","arguments":{"displayName":"Owner cheque","institution":"Example Bank","type":"cheque","accountNumber":"****1001"}}}""");

        var triage = await Post(client, """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"list_triage","arguments":{}}}""");
        var triageBody = await triage.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, triage.StatusCode);
        using var triageDoc = JsonDocument.Parse(triageBody);
        Assert.False(triageDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean(), triageBody);

        var monthly = await Post(client, """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"get_monthly_summary","arguments":{"from":"2026-03-01","to":"2027-02-28"}}}""");
        var monthlyBody = await monthly.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, monthly.StatusCode);
        using var monthlyDoc = JsonDocument.Parse(monthlyBody);
        Assert.False(monthlyDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean(), monthlyBody);
    }

    [Fact]
    public async Task Populated_ledger_import_triage_summary_rules_and_slips_succeed()
    {
        using var client = _configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", McpAppFactory.Token);
        var add = await Post(client, """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"add_account","arguments":{"displayName":"Owner cheque","institution":"Example Bank","type":"cheque","accountNumber":"****1001"}}}""");
        using var addDoc = JsonDocument.Parse(await add.Content.ReadAsStringAsync());
        var accountText = addDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString();
        using var accountDoc = JsonDocument.Parse(accountText!);
        var accountId = accountDoc.RootElement.GetProperty("accountId").GetGuid();

        var category = await Post(client, """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"create_accounting_account","arguments":{"name":"Groceries"}}}""");
        using var categoryDoc = JsonDocument.Parse(await category.Content.ReadAsStringAsync());
        var categoryText = categoryDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString();
        using var categoryBody = JsonDocument.Parse(categoryText!);
        var categoryId = categoryBody.RootElement.GetProperty("categoryId").GetGuid();

        var import = await Post(client, "{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"import_statement\",\"arguments\":{\"accountId\":\"" + accountId + "\",\"statementNumber\":1,\"periodFrom\":\"2026-10-01\",\"periodTo\":\"2026-10-31\",\"closingBalance\":1920,\"existingFile\":{\"provider\":\"Drive\",\"fileId\":\"drive-file-1\",\"fileName\":\"cheque-oct.pdf\",\"contentType\":\"application/pdf\",\"sizeBytes\":12,\"sha256\":\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\"},\"transactions\":[{\"date\":\"2026-10-15\",\"description\":\"Corner Grocer\",\"amount\":-80,\"balance\":1920,\"categoryName\":\"Groceries\",\"workNote\":\"weekly shop\"}]}}}");
        var importBody = await import.Content.ReadAsStringAsync();
        using var importDoc = JsonDocument.Parse(importBody);
        Assert.False(importDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean(), importBody);
        Assert.Contains("importedCount", importDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString(), StringComparison.Ordinal);
        using var imported = JsonDocument.Parse(importDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
        Assert.Equal(1, imported.RootElement.GetProperty("allocatedCount").GetInt32());

        var again = await Post(client, "{\"jsonrpc\":\"2.0\",\"id\":4,\"method\":\"tools/call\",\"params\":{\"name\":\"import_statement\",\"arguments\":{\"accountId\":\"" + accountId + "\",\"statementNumber\":1,\"periodTo\":\"2026-10-31\",\"closingBalance\":1920,\"transactions\":[{\"date\":\"2026-10-15\",\"description\":\"Corner Grocer\",\"amount\":-80,\"balance\":1920}]}}}");
        using var againDoc = JsonDocument.Parse(await again.Content.ReadAsStringAsync());
        Assert.Contains("skippedDuplicateCount", againDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString(), StringComparison.Ordinal);

        var triage = await Post(client, """{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"list_triage","arguments":{}}}""");
        using var triageDoc = JsonDocument.Parse(await triage.Content.ReadAsStringAsync());
        Assert.False(triageDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());

        var monthly = await Post(client, """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"get_monthly_summary","arguments":{"from":"2026-03-01","to":"2027-02-28"}}}""");
        using var monthlyDoc = JsonDocument.Parse(await monthly.Content.ReadAsStringAsync());
        Assert.False(monthlyDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());

        var rules = await Post(client, "{\"jsonrpc\":\"2.0\",\"id\":7,\"method\":\"tools/call\",\"params\":{\"name\":\"import_rules\",\"arguments\":{\"rules\":[{\"pattern\":\"Corner Grocer\",\"accountingAccountId\":\"" + categoryId + "\"}]}}}");
        using var rulesDoc = JsonDocument.Parse(await rules.Content.ReadAsStringAsync());
        Assert.False(rulesDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());
        var rulesAgain = await Post(client, "{\"jsonrpc\":\"2.0\",\"id\":8,\"method\":\"tools/call\",\"params\":{\"name\":\"import_rules\",\"arguments\":{\"rules\":[{\"pattern\":\"Corner Grocer\",\"accountingAccountId\":\"" + categoryId + "\"}]}}}");
        using var rulesAgainDoc = JsonDocument.Parse(await rulesAgain.Content.ReadAsStringAsync());
        Assert.Contains("skippedCount", rulesAgainDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString(), StringComparison.Ordinal);

        var slips = await Post(client, """{"jsonrpc":"2.0","id":9,"method":"tools/call","params":{"name":"import_slip_reference","arguments":{"slips":[{"date":"2026-10-15","supplier":"Corner Grocer","amount":80,"bucket":"other","fileName":"slip-1.pdf","link":"https://example.test/slips/1"}]}}}""");
        using var slipsDoc = JsonDocument.Parse(await slips.Content.ReadAsStringAsync());
        Assert.False(slipsDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());
        var slipsAgain = await Post(client, """{"jsonrpc":"2.0","id":10,"method":"tools/call","params":{"name":"import_slip_reference","arguments":{"slips":[{"date":"2026-10-15","supplier":"Corner Grocer","amount":80,"bucket":"other","fileName":"slip-1.pdf","link":"https://example.test/slips/1"}]}}}""");
        using var slipsAgainDoc = JsonDocument.Parse(await slipsAgain.Content.ReadAsStringAsync());
        Assert.Contains("skippedCount", slipsAgainDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString(), StringComparison.Ordinal);

        var cgt = await Post(client, """{"jsonrpc":"2.0","id":11,"method":"tools/call","params":{"name":"get_cgt_proof","arguments":{"taxYear":2026}}}""");
        using var cgtDoc = JsonDocument.Parse(await cgt.Content.ReadAsStringAsync());
        var cgtText = cgtDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString();
        Assert.Contains("itemCount", cgtText, StringComparison.Ordinal);
        using var cgtBody = JsonDocument.Parse(cgtText!);
        Assert.Equal(JsonValueKind.Null, cgtBody.RootElement.GetProperty("workbookBase64").ValueKind);
    }

    [Fact]
    public async Task Interest_rules_and_zero_amount_slips_import_and_report()
    {
        using var client = _configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", McpAppFactory.Token);
        var add = await Post(client, """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"add_account","arguments":{"displayName":"Owner cheque","institution":"Example Bank","type":"cheque","accountNumber":"****1001"}}}""");
        using var addDoc = JsonDocument.Parse(await add.Content.ReadAsStringAsync());
        var accountId = JsonDocument.Parse(addDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!).RootElement.GetProperty("accountId").GetGuid();

        var interest = await Post(client, """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"create_accounting_account","arguments":{"name":"Interest"}}}""");
        using var interestDoc = JsonDocument.Parse(await interest.Content.ReadAsStringAsync());
        var interestId = JsonDocument.Parse(interestDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!).RootElement.GetProperty("categoryId").GetGuid();

        var groceries = await Post(client, """{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"create_accounting_account","arguments":{"name":"Household goods"}}}""");
        using var groceriesDoc = JsonDocument.Parse(await groceries.Content.ReadAsStringAsync());
        var groceriesId = JsonDocument.Parse(groceriesDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!).RootElement.GetProperty("categoryId").GetGuid();

        var rules = await Post(client, "{\"jsonrpc\":\"2.0\",\"id\":4,\"method\":\"tools/call\",\"params\":{\"name\":\"import_rules\",\"arguments\":{\"rules\":[{\"pattern\":\"Corner Mart\",\"accountingAccountId\":\"" + groceriesId + "\",\"matchMode\":\"prefix\"},{\"pattern\":\"Interest charge\",\"accountingAccountId\":\"" + interestId + "\",\"matchMode\":\"exact\"}]}}}");
        using var rulesDoc = JsonDocument.Parse(await rules.Content.ReadAsStringAsync());
        Assert.False(rulesDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());

        var import = await Post(client, "{\"jsonrpc\":\"2.0\",\"id\":5,\"method\":\"tools/call\",\"params\":{\"name\":\"import_statement\",\"arguments\":{\"accountId\":\"" + accountId + "\",\"statementNumber\":2,\"periodTo\":\"2026-04-30\",\"closingBalance\":960,\"transactions\":[{\"date\":\"2026-04-02\",\"description\":\"Interest charge\",\"amount\":-40,\"balance\":960},{\"date\":\"2026-04-03\",\"description\":\"Corner Mart milk\",\"amount\":-20,\"balance\":940}]}}}");
        using var importDoc = JsonDocument.Parse(await import.Content.ReadAsStringAsync());
        using var imported = JsonDocument.Parse(importDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
        Assert.Equal(2, imported.RootElement.GetProperty("allocatedCount").GetInt32());

        var monthly = await Post(client, """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"get_monthly_summary","arguments":{"from":"2026-04-01","to":"2026-04-30"}}}""");
        using var monthlyDoc = JsonDocument.Parse(await monthly.Content.ReadAsStringAsync());
        using var monthlyBody = JsonDocument.Parse(monthlyDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
        Assert.Equal(-40m, monthlyBody.RootElement.GetProperty("interest").GetProperty("net").GetDecimal());

        var slips = await Post(client, """{"jsonrpc":"2.0","id":7,"method":"tools/call","params":{"name":"import_slip_reference","arguments":{"slips":[{"supplier":"Tax certificate","amount":0,"bucket":"tax","fileName":"cert.pdf","link":"https://example.test/certs/1","notes":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}]}}}""");
        using var slipsDoc = JsonDocument.Parse(await slips.Content.ReadAsStringAsync());
        Assert.False(slipsDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean(), await slips.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Linked_cgt_slip_appears_on_the_proof_item_and_reimport_updates_in_place()
    {
        using var client = _configured.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", McpAppFactory.Token);
        var add = await Post(client, """{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"add_account","arguments":{"displayName":"Owner cheque","institution":"Example Bank","type":"cheque","accountNumber":"****1001"}}}""");
        using var addDoc = JsonDocument.Parse(await add.Content.ReadAsStringAsync());
        var accountId = JsonDocument.Parse(addDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!).RootElement.GetProperty("accountId").GetGuid();

        var category = await Post(client, """{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"create_accounting_account","arguments":{"name":"Roof repairs","group":"Home improvements"}}}""");
        using var categoryDoc = JsonDocument.Parse(await category.Content.ReadAsStringAsync());
        Assert.False(categoryDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean());

        var import = await Post(client, "{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"import_statement\",\"arguments\":{\"accountId\":\"" + accountId + "\",\"statementNumber\":3,\"periodTo\":\"2025-06-30\",\"closingBalance\":1750,\"transactions\":[{\"date\":\"2025-06-02\",\"description\":\"Roof repair\",\"amount\":-250,\"balance\":1750,\"categoryName\":\"Roof repairs\"}]}}}");
        using var importDoc = JsonDocument.Parse(await import.Content.ReadAsStringAsync());
        Assert.False(importDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean(), await import.Content.ReadAsStringAsync());

        var listed = await Post(client, """{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"list_transactions","arguments":{"text":"Roof repair"}}}""");
        using var listedDoc = JsonDocument.Parse(await listed.Content.ReadAsStringAsync());
        using var rows = JsonDocument.Parse(listedDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
        var transactionId = rows.RootElement.EnumerateArray().First(row => row.GetProperty("description").GetString() == "Roof repair").GetProperty("transactionId").GetGuid();

        var slip = await Post(client, "{\"jsonrpc\":\"2.0\",\"id\":5,\"method\":\"tools/call\",\"params\":{\"name\":\"import_slip_reference\",\"arguments\":{\"slips\":[{\"date\":\"2025-06-02\",\"supplier\":\"Corner Hardware\",\"amount\":250,\"bucket\":\"other\",\"fileName\":\"roof.pdf\",\"link\":\"https://example.test/slips/roof\",\"transactionId\":\"" + transactionId + "\"}]}}}");
        using var slipDoc = JsonDocument.Parse(await slip.Content.ReadAsStringAsync());
        Assert.False(slipDoc.RootElement.GetProperty("result").GetProperty("isError").GetBoolean(), await slip.Content.ReadAsStringAsync());

        var cgt = await Post(client, """{"jsonrpc":"2.0","id":6,"method":"tools/call","params":{"name":"get_cgt_proof","arguments":{"taxYear":2026}}}""");
        using var cgtDoc = JsonDocument.Parse(await cgt.Content.ReadAsStringAsync());
        using var cgtBody = JsonDocument.Parse(cgtDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
        var item = cgtBody.RootElement.GetProperty("items").EnumerateArray().Single(row => row.GetProperty("supplier").GetString() == "Roof repair");
        Assert.Equal("https://example.test/slips/roof", item.GetProperty("slips")[0].GetProperty("link").GetString());
        Assert.DoesNotContain(cgtBody.RootElement.GetProperty("standaloneSlips").EnumerateArray(), row => row.GetProperty("link").GetString() == "https://example.test/slips/roof");

        var updated = await Post(client, "{\"jsonrpc\":\"2.0\",\"id\":7,\"method\":\"tools/call\",\"params\":{\"name\":\"import_slip_reference\",\"arguments\":{\"slips\":[{\"date\":\"2025-06-02\",\"supplier\":\"Corner Hardware\",\"amount\":250,\"bucket\":\"capital-gain\",\"fileName\":\"roof.pdf\",\"link\":\"https://example.test/slips/roof\",\"transactionId\":\"" + transactionId + "\"}]}}}");
        using var updatedDoc = JsonDocument.Parse(await updated.Content.ReadAsStringAsync());
        using var updatedBody = JsonDocument.Parse(updatedDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
        Assert.Equal(1, updatedBody.RootElement.GetProperty("importedCount").GetInt32());

        var again = await Post(client, "{\"jsonrpc\":\"2.0\",\"id\":8,\"method\":\"tools/call\",\"params\":{\"name\":\"import_slip_reference\",\"arguments\":{\"slips\":[{\"date\":\"2025-06-02\",\"supplier\":\"Corner Hardware\",\"amount\":250,\"bucket\":\"capital-gain\",\"fileName\":\"roof.pdf\",\"link\":\"https://example.test/slips/roof\",\"transactionId\":\"" + transactionId + "\"}]}}}");
        using var againDoc = JsonDocument.Parse(await again.Content.ReadAsStringAsync());
        using var againBody = JsonDocument.Parse(againDoc.RootElement.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
        Assert.Equal(1, againBody.RootElement.GetProperty("skippedCount").GetInt32());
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

    private static void AssertSchema(JsonElement schema)
    {
        if (schema.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String && type.GetString() == "array")
        {
            Assert.True(schema.TryGetProperty("items", out var items), "Every array schema needs items.");
            AssertSchema(items);
        }

        if (schema.TryGetProperty("properties", out var properties) && properties.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in properties.EnumerateObject())
            {
                AssertSchema(property.Value);
            }

            if (schema.TryGetProperty("required", out var required) && required.ValueKind == JsonValueKind.Array)
            {
                foreach (var name in required.EnumerateArray())
                {
                    Assert.True(properties.TryGetProperty(name.GetString() ?? "", out _), "required key " + name.GetString() + " is missing from properties.");
                }
            }
        }
    }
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
