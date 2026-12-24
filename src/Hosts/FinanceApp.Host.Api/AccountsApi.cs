using System.Net;
using System.Text.Json;
using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Identity.Adapters.Google;
using Microsoft.Extensions.Configuration;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Azure.Functions.Worker.Http;

namespace FinanceApp.Host.Api;

/// <summary>
/// Explicit HTTP triggers for the two phase 0 routes. A catch-all plus file upload is the ADR-0012 spike and is not implemented here.
/// </summary>
public sealed class AccountsApi(
    IEnumerable<IEndpoint> endpoints,
    IRequestUserSource users,
    ICorrelationContext correlation,
    IRequestAuthenticator auth,
    IConfiguration configuration,
    ILogger<AccountsApi> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Function("ListAccounts")]
    public Task<HttpResponseData> List(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "accounts")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/accounts", cancellationToken);

    [Function("AddAccount")]
    public Task<HttpResponseData> Add(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "accounts")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/accounts", cancellationToken);

    [Function("CorsOptions")]
    public HttpResponseData Options(
        [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "{*path}")] HttpRequestData request,
        string path)
    {
        _ = path;
        var response = request.CreateResponse(HttpStatusCode.NoContent);
        AddCors(response);
        return response;
    }

    [Function("ListCards")]
    public Task<HttpResponseData> ListCards(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "cards")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/cards", cancellationToken);

    [Function("AddCard")]
    public Task<HttpResponseData> AddCard(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "cards")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/cards", cancellationToken);

    [Function("RemoveCard")]
    public Task<HttpResponseData> RemoveCard(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "cards/{cardId}")] HttpRequestData request,
        string cardId,
        CancellationToken cancellationToken) =>
        Dispatch(request, "DELETE", "/cards/{cardId}", cancellationToken, new Dictionary<string, string> { ["cardId"] = cardId });

    [Function("RevealAccountNumber")]
    public Task<HttpResponseData> RevealAccountNumber(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "accounts/{accountId}/number")] HttpRequestData request,
        string accountId,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/accounts/{accountId}/number", cancellationToken, new Dictionary<string, string> { ["accountId"] = accountId });

    [Function("RevealCardNumber")]
    public Task<HttpResponseData> RevealCardNumber(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "cards/{cardId}/number")] HttpRequestData request,
        string cardId,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/cards/{cardId}/number", cancellationToken, new Dictionary<string, string> { ["cardId"] = cardId });

    [Function("MatchNumber")]
    public Task<HttpResponseData> MatchNumber(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "numbers/match")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/numbers/match", cancellationToken);

    [Function("ListStatementGaps")]
    public Task<HttpResponseData> ListStatementGaps(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "statement-gaps")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/statement-gaps", cancellationToken);

    [Function("ImportStatement")]
    public Task<HttpResponseData> ImportStatement(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "statements")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/statements", cancellationToken);

    [Function("ListStatements")]
    public Task<HttpResponseData> ListStatements(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "statements")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/statements", cancellationToken);

    [Function("DownloadStatement")]
    public Task<HttpResponseData> DownloadStatement(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "statements/{statementId}/file")] HttpRequestData request,
        string statementId,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/statements/{statementId}/file", cancellationToken, new Dictionary<string, string> { ["statementId"] = statementId });

    [Function("ListTransactions")]
    public Task<HttpResponseData> ListTransactions(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "transactions")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/transactions", cancellationToken);

    [Function("GetTransaction")]
    public Task<HttpResponseData> GetTransaction(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "transactions/{transactionId}")] HttpRequestData request,
        string transactionId,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/transactions/{transactionId}", cancellationToken, new Dictionary<string, string> { ["transactionId"] = transactionId });

    [Function("SignIn")]
    public Task<HttpResponseData> SignIn(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "sign-in")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/sign-in", cancellationToken);

    [Function("AddAllowListEntry")]
    public Task<HttpResponseData> AddAllowListEntry(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "allow-list")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/allow-list", cancellationToken);

    [Function("GrantCategory")]
    public Task<HttpResponseData> GrantCategory(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "category-grants")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/category-grants", cancellationToken);

    [Function("ExportTransactions")]
    public Task<HttpResponseData> ExportTransactions(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "exports/transactions")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/exports/transactions", cancellationToken);

    [Function("ListCategories")]
    public Task<HttpResponseData> ListCategories(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "categories")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/categories", cancellationToken);

    [Function("AddCategory")]
    public Task<HttpResponseData> AddCategory(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "categories")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/categories", cancellationToken);

    [Function("ListAreas")]
    public Task<HttpResponseData> ListAreas(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "areas")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/areas", cancellationToken);

    [Function("AddArea")]
    public Task<HttpResponseData> AddArea(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "areas")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/areas", cancellationToken);

    [Function("ImportRules")]
    public Task<HttpResponseData> ImportRules(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "rules/import")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/rules/import", cancellationToken);

    [Function("ProposeRule")]
    public Task<HttpResponseData> ProposeRule(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "rules")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/rules", cancellationToken);

    [Function("ListPendingRules")]
    public Task<HttpResponseData> ListPendingRules(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "rules/pending")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/rules/pending", cancellationToken);

    [Function("RejectRule")]
    public Task<HttpResponseData> RejectRule(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "rules/{ruleId}/reject")] HttpRequestData request,
        string ruleId,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/rules/{ruleId}/reject", cancellationToken, new Dictionary<string, string> { ["ruleId"] = ruleId });

    [Function("DryRunRule")]
    public Task<HttpResponseData> DryRunRule(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "rules/{ruleId}/dry-run")] HttpRequestData request,
        string ruleId,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/rules/{ruleId}/dry-run", cancellationToken, new Dictionary<string, string> { ["ruleId"] = ruleId });

    [Function("ApproveRule")]
    public Task<HttpResponseData> ApproveRule(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "rules/{ruleId}/approve")] HttpRequestData request,
        string ruleId,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/rules/{ruleId}/approve", cancellationToken, new Dictionary<string, string> { ["ruleId"] = ruleId });

    [Function("ListTriage")]
    public Task<HttpResponseData> ListTriage(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "triage")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/triage", cancellationToken);

    [Function("ResolveTriage")]
    public Task<HttpResponseData> ResolveTriage(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "triage")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/triage", cancellationToken);

    [Function("MarkMixedSupplier")]
    public Task<HttpResponseData> MarkMixedSupplier(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "suppliers/mixed")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/suppliers/mixed", cancellationToken);

    [Function("ListSlips")]
    public Task<HttpResponseData> ListSlips(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "slips")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/slips", cancellationToken);

    [Function("ImportSlipReference")]
    public Task<HttpResponseData> ImportSlipReference(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "slips/references")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/slips/references", cancellationToken);

    [Function("CaptureSlip")]
    public Task<HttpResponseData> CaptureSlip(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "slips")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/slips", cancellationToken);

    [Function("AllocateSlipLine")]
    public Task<HttpResponseData> AllocateSlipLine(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "slips/lines")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/slips/lines", cancellationToken);

    [Function("SuggestSlipMatches")]
    public Task<HttpResponseData> SuggestSlipMatches(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "slips/{slipId}/matches")] HttpRequestData request,
        string slipId,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/slips/{slipId}/matches", cancellationToken, new Dictionary<string, string> { ["slipId"] = slipId });

    [Function("AttachSlipPages")]
    public Task<HttpResponseData> AttachSlipPages(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "slips/pages")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/slips/pages", cancellationToken);

    [Function("StoreSlipPdf")]
    public Task<HttpResponseData> StoreSlipPdf(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "slips/pdf")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/slips/pdf", cancellationToken);

    [Function("MatchSlip")]
    public Task<HttpResponseData> MatchSlip(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "slips/match")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/slips/match", cancellationToken);

    [Function("SplitTransaction")]
    public Task<HttpResponseData> SplitTransaction(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "transactions/split")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/transactions/split", cancellationToken);

    [Function("DrainOutbox")]
    public Task<HttpResponseData> DrainOutbox(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "system/outbox/drain")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/system/outbox/drain", cancellationToken);

    [Function("RecordBalance")]
    public Task<HttpResponseData> RecordBalance(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "balances")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/balances", cancellationToken);

    [Function("ShareAccount")]
    public Task<HttpResponseData> ShareAccount(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "account-shares")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", "/account-shares", cancellationToken);

    private async Task<HttpResponseData> Dispatch(
        HttpRequestData request,
        string method,
        string template,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<string, string>? route = null)
    {
        if (request.Headers.TryGetValues("Content-Type", out var contentTypes)
            && contentTypes.Any(DirectUploadPolicy.IsMultipart))
        {
            var rejected = request.CreateResponse(HttpStatusCode.UnsupportedMediaType);
            AddCors(rejected);
            await rejected.WriteStringAsync(
                JsonSerializer.Serialize(new { code = "Upload.NotAccepted", message = DirectUploadPolicy.Rejection }, Json),
                cancellationToken);
            return rejected;
        }

        var anonymous = template == "/sign-in";
        if (!anonymous)
        {
            AuthenticatedRequest? authenticated;
            try
            {
                authenticated = await auth.AuthenticateAsync(
                    First(request, "Authorization"),
                    First(request, "X-User-Id"),
                    First(request, "X-App-Owner"),
                    cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return await FailureResponse.WriteAsync(request, ex, logger, AddCors, method, template);
            }

            if (authenticated is null)
            {
                var missing = request.CreateResponse(HttpStatusCode.Unauthorized);
                AddCors(missing);
                await missing.WriteStringAsync(
                    JsonSerializer.Serialize(new { code = "Auth.UserRequired", message = auth.IsStub ? "Send X-User-Id. Auth mode is Stub." : "Send Authorization: Bearer with a Google ID token." }, Json),
                    cancellationToken);
                return missing;
            }

            users.Set(authenticated.UserId, authenticated.IsAppOwner);
        }
        correlation.Set(ReadCorrelation(request));

        var endpoint = endpoints.Single(candidate =>
            string.Equals(candidate.Route.Method, method, StringComparison.OrdinalIgnoreCase)
            && candidate.Route.Template == template);

        var body = request.Body is null ? "" : await new StreamReader(request.Body).ReadToEndAsync(cancellationToken);
        var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var rawQuery = request.Url.Query.TrimStart('?');
        if (rawQuery.Length > 0)
        {
            foreach (var pair in rawQuery.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = pair.Split('=', 2);
                var key = Uri.UnescapeDataString(parts[0]);
                var value = parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : "";
                query[key] = value;
            }
        }

        EndpointResult result;
        try
        {
            result = await endpoint.Handle(new EndpointRequest { Body = body, Query = query, Route = route ?? new Dictionary<string, string>() }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return await FailureResponse.WriteAsync(request, ex, logger, AddCors, method, template);
        }

        var response = request.CreateResponse((HttpStatusCode)result.Status);
        AddCors(response);
        if (result.FileBytes is not null)
        {
            response.Headers.Add("Content-Type", string.IsNullOrWhiteSpace(result.ContentType) ? "application/octet-stream" : result.ContentType);
            response.Headers.Add("Content-Disposition", "attachment; filename=\"" + SafeFileName(result.FileName) + "\"");
            response.Headers.Add("Access-Control-Expose-Headers", "Content-Disposition,Content-Type");
            await response.Body.WriteAsync(result.FileBytes, cancellationToken);
            return response;
        }

        response.Headers.Add("Content-Type", "application/json");
        await response.WriteStringAsync(JsonSerializer.Serialize(result.Body, Json), cancellationToken);
        return response;
    }

    private static string SafeFileName(string? fileName)
    {
        var name = Path.GetFileName(fileName ?? "statement.bin");
        return string.IsNullOrWhiteSpace(name) ? "statement.bin" : name.Replace("\"", "", StringComparison.Ordinal);
    }

    private static string? First(HttpRequestData request, string name) =>
        request.Headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;

    private static Guid ReadCorrelation(HttpRequestData request)
    {
        if (request.Headers.TryGetValues("X-Correlation-Id", out var values)
            && Guid.TryParse(values.FirstOrDefault(), out var supplied)
            && supplied != Guid.Empty)
        {
            return supplied;
        }

        return Guid.NewGuid();
    }

    private void AddCors(HttpResponseData response)
    {
        var origin = configuration["Cors:Origin"];
        response.Headers.Add("Access-Control-Allow-Origin", string.IsNullOrWhiteSpace(origin) ? "*" : origin.Trim());
        response.Headers.Add("Access-Control-Allow-Headers", "Content-Type,Authorization,X-User-Id,X-App-Owner,X-Correlation-Id");
        response.Headers.Add("Access-Control-Allow-Methods", "GET,POST,DELETE,OPTIONS");
    }
}
