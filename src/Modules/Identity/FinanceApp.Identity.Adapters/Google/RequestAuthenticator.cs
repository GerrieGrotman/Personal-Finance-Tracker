using FinanceApp.Identity.Application.Ports;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace FinanceApp.Identity.Adapters.Google;

public sealed record AuthenticatedRequest(Guid UserId, bool IsAppOwner);

public interface IRequestAuthenticator
{
    bool IsStub { get; }

    Task<AuthenticatedRequest?> AuthenticateAsync(
        string? authorization,
        string? userId,
        string? appOwner,
        CancellationToken cancellationToken);
}

internal sealed class RequestAuthenticator(IHostEnvironment environment, IConfiguration configuration, IIdTokenValidator tokens, IAllowList allowList) : IRequestAuthenticator
{
    public bool IsStub => !ApiAuthPolicy.IsProduction(environment.EnvironmentName)
        && string.Equals(ApiAuthPolicy.ResolveMode(environment.EnvironmentName, configuration), ApiAuthPolicy.Stub, StringComparison.OrdinalIgnoreCase);

    public async Task<AuthenticatedRequest?> AuthenticateAsync(
        string? authorization,
        string? userId,
        string? appOwner,
        CancellationToken cancellationToken)
    {
        if (IsStub)
        {
            return Guid.TryParse(userId, out var id) && id != Guid.Empty
                ? new AuthenticatedRequest(id, string.Equals(appOwner, "true", StringComparison.OrdinalIgnoreCase))
                : null;
        }

        var token = Bearer(authorization);
        if (token is null)
        {
            return null;
        }

        var subject = await tokens.SubjectAsync(token, cancellationToken);
        if (string.IsNullOrWhiteSpace(subject))
        {
            return null;
        }

        var entry = await allowList.FindBySubjectAsync(subject, cancellationToken);
        if (entry is null || !entry.IsActive)
        {
            return null;
        }

        return new AuthenticatedRequest(entry.Id.Value, entry.Role == "Owner");
    }

    private static string? Bearer(string? authorization)
    {
        if (string.IsNullOrWhiteSpace(authorization))
        {
            return null;
        }

        const string prefix = "Bearer ";
        return authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? authorization[prefix.Length..].Trim()
            : null;
    }
}
