using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Ledger.Contracts;

namespace FinanceApp.Identity.Adapters;

/// <summary>
/// Every request, including the stub user id, gets category grants and account shares from the database.
/// The app-owner flag does not add accounts or categories.
/// </summary>
internal sealed class ComposedAccessScopeProvider(
    ICurrentUser user,
    IAccountAccessQueries accounts,
    IAllowList allowList) : IAccessScopeProvider
{
    public async Task<AccessScope> CurrentAsync(CancellationToken cancellationToken)
    {
        var access = await accounts.ForUserAsync(user.Id.Value, cancellationToken);
        var grants = access.ToDictionary(pair => pair.Key, pair => (AccountAccessLevel)pair.Value);
        var entry = await allowList.FindByIdAsync(user.Id.Value, cancellationToken);
        var seesAllCategories = entry?.Role == "Owner";
        var rights = new List<Right> { Right.View, Right.Upload, Right.ManageAccounts };
        if (seesAllCategories || entry?.Categories.Count > 0)
        {
            rights.Add(Right.EditCategory);
        }

        return AccessScope.Create(
            user.Id,
            user.IsAppOwner,
            rights,
            entry?.Categories,
            grants,
            seesAllCategories);
    }
}
