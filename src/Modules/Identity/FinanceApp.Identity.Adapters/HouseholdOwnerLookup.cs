using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Contracts;

namespace FinanceApp.Identity.Adapters;

internal sealed class HouseholdOwnerLookup(IAllowList allowList) : IHouseholdOwner
{
    public async Task<HouseholdOwner?> FindAsync(string? subjectOverride, CancellationToken cancellationToken)
    {
        var entry = string.IsNullOrWhiteSpace(subjectOverride)
            ? await allowList.FindOwnerAsync(cancellationToken)
            : await allowList.FindBySubjectAsync(subjectOverride.Trim(), cancellationToken);
        return entry is null ? null : new HouseholdOwner(entry.Id.Value, entry.Role == "Owner");
    }
}
