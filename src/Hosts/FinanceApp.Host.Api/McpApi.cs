using System.Net;
using FinanceApp.Mcp;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;

namespace FinanceApp.Host.Api;

public sealed class McpApi(McpGateway mcp, IConfiguration configuration)
{
    [Function("Mcp")]
    public async Task<HttpResponseData> Handle(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", "delete", "options", "put", "patch", Route = "mcp")] HttpRequestData request,
        CancellationToken cancellationToken)
    {
        if (string.Equals(request.Method, "OPTIONS", StringComparison.OrdinalIgnoreCase))
        {
            var options = request.CreateResponse(HttpStatusCode.NoContent);
            AddCors(options);
            return options;
        }

        var body = request.Body is null ? "" : await new StreamReader(request.Body).ReadToEndAsync(cancellationToken);
        var authorization = request.Headers.TryGetValues("Authorization", out var values) ? values.FirstOrDefault() : null;
        var result = await mcp.HandleAsync(request.Method, authorization, body, cancellationToken);
        var response = request.CreateResponse((HttpStatusCode)result.Status);
        AddCors(response);
        if (result.Status == 405)
        {
            response.Headers.Add("Allow", "POST");
        }

        if (!string.IsNullOrEmpty(result.Body))
        {
            response.Headers.Add("Content-Type", result.ContentType);
            await response.WriteStringAsync(result.Body, cancellationToken);
        }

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
