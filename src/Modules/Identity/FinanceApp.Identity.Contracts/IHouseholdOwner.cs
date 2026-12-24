namespace FinanceApp.Identity.Contracts;

/// <summary>Resolves the household owner the MCP adapter runs as.</summary>
public interface IHouseholdOwner
{
    Task<HouseholdOwner?> FindAsync(string? subjectOverride, CancellationToken cancellationToken);
}

public sealed record HouseholdOwner(Guid UserId, bool IsAppOwner);
