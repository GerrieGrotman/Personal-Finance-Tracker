using System.Net;
using System.Text.Json;
using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;

namespace FinanceApp.Host.Api;

/// <summary>
/// Explicit HTTP triggers for the two phase 0 routes. A catch-all plus file upload is the ADR-0012 spike and is not implemented here.
/// </summary>
public sealed class AccountsApi(
    IEnumerable<IEndpoint> endpoints,
    IRequestUserSource users,
    ICorrelationContext correlation)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Function("ListAccounts")]
    public Task<HttpResponseData> List(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "accounts")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", cancellationToken);

    [Function("AddAccount")]
    public Task<HttpResponseData> Add(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "accounts")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "POST", cancellationToken);

    [Function("AccountsOptions")]
    public HttpResponseData Options(
        [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "accounts")] HttpRequestData request)
    {
        var response = request.CreateResponse(HttpStatusCode.NoContent);
        AddCors(response);
        return response;
    }

    private async Task<HttpResponseData> Dispatch(
        HttpRequestData request,
        string method,
        CancellationToken cancellationToken)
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

        if (!TryReadUser(request, out var userId, out var appOwner))
        {
            var missing = request.CreateResponse(HttpStatusCode.Unauthorized);
            AddCors(missing);
            await missing.WriteStringAsync(
                JsonSerializer.Serialize(new { code = "Auth.UserRequired", message = "Send X-User-Id. Auth mode is Stub." }, Json),
                cancellationToken);
            return missing;
        }

        users.Set(userId, appOwner);
        correlation.Set(ReadCorrelation(request));

        var endpoint = endpoints.Single(candidate =>
            string.Equals(candidate.Route.Method, method, StringComparison.OrdinalIgnoreCase)
            && candidate.Route.Template == "/accounts");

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

        var result = await endpoint.Handle(new EndpointRequest { Body = body, Query = query }, cancellationToken);
        var response = request.CreateResponse((HttpStatusCode)result.Status);
        response.Headers.Add("Content-Type", "application/json");
        AddCors(response);
        await response.WriteStringAsync(JsonSerializer.Serialize(result.Body, Json), cancellationToken);
        return response;
    }

    private static bool TryReadUser(HttpRequestData request, out Guid userId, out bool appOwner)
    {
        userId = Guid.Empty;
        appOwner = false;
        if (!request.Headers.TryGetValues("X-User-Id", out var values))
        {
            return false;
        }

        if (!Guid.TryParse(values.FirstOrDefault(), out userId) || userId == Guid.Empty)
        {
            return false;
        }

        if (request.Headers.TryGetValues("X-App-Owner", out var ownerValues))
        {
            appOwner = string.Equals(ownerValues.FirstOrDefault(), "true", StringComparison.OrdinalIgnoreCase);
        }

        return true;
    }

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

    private static void AddCors(HttpResponseData response)
    {
        response.Headers.Add("Access-Control-Allow-Origin", "*");
        response.Headers.Add("Access-Control-Allow-Headers", "Content-Type,X-User-Id,X-App-Owner,X-Correlation-Id");
        response.Headers.Add("Access-Control-Allow-Methods", "GET,POST,OPTIONS");
    }
}
