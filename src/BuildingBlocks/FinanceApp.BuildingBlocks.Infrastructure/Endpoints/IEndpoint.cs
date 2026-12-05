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

    public static EndpointResult Ok(object? body) => new() { Status = 200, Body = body };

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
