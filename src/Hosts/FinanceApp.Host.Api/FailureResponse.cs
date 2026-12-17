using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace FinanceApp.Host.Api;

/// <summary>
/// Turns an unhandled exception into a JSON 500 that still carries the CORS headers,
/// so the browser can read it. The body names the exception type and a short message only:
/// no stack trace, and anything that looks like a connection string or secret is masked.
/// </summary>
internal static partial class FailureResponse
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<HttpResponseData> WriteAsync(
        HttpRequestData request,
        Exception exception,
        ILogger logger,
        Action<HttpResponseData> addCors,
        string method,
        string template)
    {
        var root = Root(exception);
        logger.LogError(exception, "Unhandled exception on {Method} {Route}: {ExceptionType}", method, template, root.GetType().FullName);

        var response = request.CreateResponse(HttpStatusCode.InternalServerError);
        response.Headers.Add("Content-Type", "application/json");
        addCors(response);
        var body = new
        {
            code = "Server.Unhandled",
            exception = root.GetType().Name,
            message = Short(root.Message),
            route = $"{method} {template}"
        };
        await response.WriteStringAsync(JsonSerializer.Serialize(body, Json));
        return response;
    }

    private static Exception Root(Exception exception)
    {
        while (exception.InnerException is not null && exception is System.Reflection.TargetInvocationException or AggregateException)
        {
            exception = exception.InnerException;
        }

        return exception;
    }

    internal static string Short(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return "";
        }

        var text = message.ReplaceLineEndings(" ").Trim();
        text = SecretPattern().Replace(text, "$1=***");
        return text.Length <= 200 ? text : text[..200] + "…";
    }

    [GeneratedRegex(@"(?i)\b(password|pwd|accountkey|sharedaccesssignature|sig|secret|token)\s*=\s*[^;\s]+")]
    private static partial Regex SecretPattern();
}
