using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Application.Slices.ListAccounts;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Slices.ListAccounts;

internal sealed class ListAccountsQueryHandler(LedgerDbContext db)
    : IScopedQueryHandler<ListAccountsQuery, IReadOnlyList<AccountListItemDto>>
{
    public async Task<IReadOnlyList<AccountListItemDto>> Handle(
        ListAccountsQuery query,
        AccessScope scope,
        CancellationToken cancellationToken)
    {
        var accounts = db.Accounts.AsNoTracking();
        var visible = scope.ApplyTo(accounts, accountColumn: row => row.Id, ownerColumn: row => row.OwnerId);
        if (!string.IsNullOrWhiteSpace(query.DisplayNameContains))
        {
            var term = query.DisplayNameContains.Trim();
            visible = visible.Where(row => row.DisplayName.Contains(term));
        }

        return await visible
            .OrderBy(row => row.DisplayName)
            .Select(row => new AccountListItemDto(
                row.Id,
                row.DisplayName,
                row.Institution,
                row.Type,
                row.MaskedNumber,
                row.OpeningBalance,
                row.OpeningDate,
                row.OwnerId))
            .ToListAsync(cancellationToken);
    }
}
