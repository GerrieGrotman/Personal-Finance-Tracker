using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace FinanceApp.BuildingBlocks.Infrastructure.Endpoints;

public readonly record struct EndpointRoute(string Method, string Template)
{
    public static EndpointRoute Get(string template) => new("GET", template);

    public static EndpointRoute Post(string template) => new("POST", template);

    public static EndpointRoute Delete(string template) => new("DELETE", template);
}

public sealed class EndpointRequest
{
    public string? Body { get; init; }

    public IReadOnlyDictionary<string, string> Query { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, string> Route { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}

public sealed class EndpointResult
{
    public int Status { get; init; }

    public object? Body { get; init; }

    public byte[]? FileBytes { get; init; }

    public string? ContentType { get; init; }

    public string? FileName { get; init; }

    public static EndpointResult Ok(object? body) => new() { Status = 200, Body = body };

    public static EndpointResult File(byte[] bytes, string contentType, string fileName) =>
        new() { Status = 200, FileBytes = bytes, ContentType = contentType, FileName = fileName };

    public static EndpointResult NotFound(object? body) => new() { Status = 404, Body = body };

    public static EndpointResult Created(object? body) => new() { Status = 201, Body = body };

    public static EndpointResult BadRequest(object? body) => new() { Status = 400, Body = body };

    public static EndpointResult Forbidden(object? body) => new() { Status = 403, Body = body };

    public static EndpointResult Unauthorized(object? body) => new() { Status = 401, Body = body };
}

/// <summary>
/// A framework-neutral driving adapter. The Functions host maps HTTP onto this.
/// <c>ISender</c> is constructor-injected so the host does not reference Application (section 0.4).
/// </summary>
public interface IEndpoint
{
    EndpointRoute Route { get; }

    Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken);
}

public static class EndpointJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static bool TryRead<T>(string? json, [NotNullWhen(true)] out T? value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            value = JsonSerializer.Deserialize<T>(json, Options);
            return value is not null;
        }
        catch (JsonException)
        {
            value = default;
            return false;
        }
    }
}
