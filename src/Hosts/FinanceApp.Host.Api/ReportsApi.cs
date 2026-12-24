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

public sealed class ReportsApi(
    IEnumerable<IEndpoint> endpoints,
    IRequestUserSource users,
    ICorrelationContext correlation,
    IRequestAuthenticator auth,
    IConfiguration configuration,
    ILogger<ReportsApi> logger)
{
    [Function("GetSpendingByCardMonth")]
    public Task<HttpResponseData> Spending(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "reports/spending")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/reports/spending", cancellationToken);

    [Function("GetInterestByAccountMonth")]
    public Task<HttpResponseData> Interest(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "reports/interest")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/reports/interest", cancellationToken);

    [Function("GetNetBalance")]
    public Task<HttpResponseData> NetBalance(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "reports/net-balance")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/reports/net-balance", cancellationToken);

    [Function("GetCgtProof")]
    public Task<HttpResponseData> CgtProof(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "reports/cgt-proof")] HttpRequestData request,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/reports/cgt-proof", cancellationToken);

    [Function("ExportPreset")]
    public Task<HttpResponseData> Preset(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "reports/presets/{preset}")] HttpRequestData request,
        string preset,
        CancellationToken cancellationToken) =>
        Dispatch(request, "GET", "/reports/presets/{preset}", cancellationToken, new Dictionary<string, string> { ["preset"] = preset });

    private async Task<HttpResponseData> Dispatch(
        HttpRequestData request,
        string method,
        string template,
        CancellationToken cancellationToken,
        IReadOnlyDictionary<string, string>? route = null)
    {
        AuthenticatedRequest? authenticated;
        try
        {
            authenticated = await auth.AuthenticateAsync(
                request.Headers.TryGetValues("Authorization", out var authorization) ? authorization.FirstOrDefault() : null,
                request.Headers.TryGetValues("X-User-Id", out var usersHeader) ? usersHeader.FirstOrDefault() : null,
                request.Headers.TryGetValues("X-App-Owner", out var ownerHeader) ? ownerHeader.FirstOrDefault() : null,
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
            return missing;
        }

        users.Set(authenticated.UserId, authenticated.IsAppOwner);
        correlation.Set(Guid.NewGuid());
        var endpoint = endpoints.Single(candidate => candidate.Route.Method == method && candidate.Route.Template == template);
        var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var rawQuery = request.Url.Query.TrimStart('?');
        if (rawQuery.Length > 0)
        {
            foreach (var pair in rawQuery.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = pair.Split('=', 2);
                query[Uri.UnescapeDataString(parts[0])] = parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : "";
            }
        }

        EndpointResult result;
        try
        {
            result = await endpoint.Handle(new EndpointRequest { Body = "", Query = query, Route = route ?? new Dictionary<string, string>() }, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return await FailureResponse.WriteAsync(request, ex, logger, AddCors, method, template);
        }

        var response = request.CreateResponse((HttpStatusCode)result.Status);
        response.Headers.Add("Content-Type", "application/json");
        AddCors(response);
        await response.WriteStringAsync(JsonSerializer.Serialize(result.Body, new JsonSerializerOptions(JsonSerializerDefaults.Web)), cancellationToken);
        return response;
    }

    private void AddCors(HttpResponseData response)
    {
        var origin = configuration["Cors:Origin"];
        response.Headers.Add("Access-Control-Allow-Origin", string.IsNullOrWhiteSpace(origin) ? "*" : origin.Trim());
        response.Headers.Add("Access-Control-Allow-Headers", "Content-Type,Authorization,X-User-Id,X-App-Owner,X-Correlation-Id");
        response.Headers.Add("Access-Control-Allow-Methods", "GET,POST,DELETE,OPTIONS");
    }
}
