using System.Text.Json;
using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Adapters;
using FinanceApp.Documents.Adapters;
using FinanceApp.Identity.Adapters;
using FinanceApp.Identity.Adapters.Google;
using FinanceApp.Ledger.Adapters;
using FinanceApp.Mcp;
using FinanceApp.Reporting.Adapters;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddFinanceInfrastructure();
builder.Services.AddCategorisationModule(builder.Configuration);
builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddLedgerModule(builder.Configuration);
builder.Services.AddReportingModule(builder.Configuration);
builder.Services.AddDocumentsModule(builder.Configuration);
builder.Services.AddFinanceMcp();

var app = builder.Build();
ApiAuthPolicy.EnsureSafe(app.Environment.EnvironmentName, app.Configuration);
if (string.Equals(app.Configuration["Database:EnsureCreated"], "true", StringComparison.OrdinalIgnoreCase))
{
    LedgerModule.EnsureCreated(app.Services);
    CategorisationModule.EnsureCreated(app.Services);
    IdentityModule.EnsureCreated(app.Services);
    DocumentsModule.EnsureCreated(app.Services);
}

if (string.Equals(app.Configuration["Identity:SeedSampleUsers"], "true", StringComparison.OrdinalIgnoreCase))
{
    IdentityModule.SeedSampleUsers(app.Services);
}

app.MapMethods("/api/mcp", ["GET", "POST", "DELETE", "OPTIONS", "PUT", "PATCH"], McpAsync);
app.MapMethods("/api/{**rest}", ["GET", "POST", "DELETE", "OPTIONS"], DispatchAsync);
app.Run();

async Task McpAsync(HttpContext http, McpGateway mcp)
{
    AddCors(http);
    if (HttpMethods.IsOptions(http.Request.Method))
    {
        http.Response.StatusCode = StatusCodes.Status204NoContent;
        return;
    }

    var body = http.Request.ContentLength is 0 or null ? "" : await new StreamReader(http.Request.Body).ReadToEndAsync(http.RequestAborted);
    var result = await mcp.HandleAsync(http.Request.Method, http.Request.Headers.Authorization.ToString(), body, http.RequestAborted);
    http.Response.StatusCode = result.Status;
    if (result.Status == StatusCodes.Status405MethodNotAllowed)
    {
        http.Response.Headers.Allow = "POST";
    }

    if (!string.IsNullOrEmpty(result.Body))
    {
        http.Response.ContentType = result.ContentType;
        await http.Response.WriteAsync(result.Body, http.RequestAborted);
    }
}

async Task DispatchAsync(
    HttpContext http,
    IEnumerable<IEndpoint> endpoints,
    IRequestUserSource users,
    ICorrelationContext correlation,
    IRequestAuthenticator auth)
{
    AddCors(http);
    if (HttpMethods.IsOptions(http.Request.Method))
    {
        http.Response.StatusCode = StatusCodes.Status204NoContent;
        return;
    }

    if (http.Request.ContentType is not null && DirectUploadPolicy.IsMultipart(http.Request.ContentType))
    {
        http.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
        await http.Response.WriteAsJsonAsync(new { code = "Upload.NotAccepted", message = DirectUploadPolicy.Rejection });
        return;
    }

    var path = "/" + (http.Request.RouteValues["rest"]?.ToString() ?? "").Trim('/');
    var endpoint = endpoints.FirstOrDefault(candidate =>
        string.Equals(candidate.Route.Method, http.Request.Method, StringComparison.OrdinalIgnoreCase)
        && TryMatch(candidate.Route.Template, path, out _));
    if (endpoint is null || !TryMatch(endpoint.Route.Template, path, out var route))
    {
        http.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    var anonymous = path == "/sign-in";
    if (!anonymous)
    {
        var authenticated = await auth.AuthenticateAsync(
            http.Request.Headers.Authorization.ToString(),
            http.Request.Headers.TryGetValue("X-User-Id", out var userValues) ? userValues.FirstOrDefault() : null,
            http.Request.Headers.TryGetValue("X-App-Owner", out var ownerValues) ? ownerValues.FirstOrDefault() : null,
            http.RequestAborted);
        if (authenticated is null)
        {
            http.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await http.Response.WriteAsJsonAsync(new { code = "Auth.UserRequired", message = auth.IsStub ? "Send X-User-Id. Auth mode is Stub." : "Send Authorization: Bearer with a Google ID token." });
            return;
        }

        users.Set(authenticated.UserId, authenticated.IsAppOwner);
    }

    correlation.Set(Guid.NewGuid());
    var body = http.Request.ContentLength is 0 or null ? "" : await new StreamReader(http.Request.Body).ReadToEndAsync(http.RequestAborted);
    var query = http.Request.Query.ToDictionary(pair => pair.Key, pair => pair.Value.ToString(), StringComparer.OrdinalIgnoreCase);
    var result = await endpoint.Handle(new EndpointRequest { Body = body, Query = query, Route = route }, http.RequestAborted);
    http.Response.StatusCode = result.Status;
    if (result.FileBytes is not null)
    {
        http.Response.ContentType = string.IsNullOrWhiteSpace(result.ContentType) ? "application/octet-stream" : result.ContentType;
        var fileName = Path.GetFileName(result.FileName ?? "statement.bin");
        http.Response.Headers.ContentDisposition = "attachment; filename=\"" + fileName.Replace("\"", "", StringComparison.Ordinal) + "\"";
        http.Response.Headers.Append("Access-Control-Expose-Headers", "Content-Disposition,Content-Type");
        await http.Response.Body.WriteAsync(result.FileBytes, http.RequestAborted);
        return;
    }

    if (result.Body is not null)
    {
        await http.Response.WriteAsJsonAsync(result.Body, new JsonSerializerOptions(JsonSerializerDefaults.Web), http.RequestAborted);
    }
}

static bool TryMatch(string template, string path, out Dictionary<string, string> route)
{
    route = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    var expected = template.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
    var actual = path.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
    if (expected.Length != actual.Length)
    {
        return false;
    }

    for (var index = 0; index < expected.Length; index++)
    {
        var token = expected[index];
        if (token.Length > 2 && token[0] == '{' && token[^1] == '}')
        {
            route[token[1..^1]] = Uri.UnescapeDataString(actual[index]);
            continue;
        }

        if (!string.Equals(token, actual[index], StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
    }

    return true;
}

void AddCors(HttpContext http)
{
    var origin = app.Configuration["Cors:Origin"];
    http.Response.Headers.Append("Access-Control-Allow-Origin", string.IsNullOrWhiteSpace(origin) ? "*" : origin.Trim());
    http.Response.Headers.Append("Access-Control-Allow-Headers", "Content-Type,Authorization,X-User-Id,X-App-Owner,X-Correlation-Id");
    http.Response.Headers.Append("Access-Control-Allow-Methods", "GET,POST,DELETE,OPTIONS");
}

public partial class Program;

