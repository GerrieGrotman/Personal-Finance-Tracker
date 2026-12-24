using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Application.Slices.ListAccounts;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Ledger.Domain.Statements;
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

        var rows = await visible.OrderBy(row => row.DisplayName).ToListAsync(cancellationToken);
        var ids = rows.Select(row => row.Id).ToHashSet();
        var snapshots = (await db.BalanceSnapshots.AsNoTracking().ToListAsync(cancellationToken))
            .Where(row => ids.Contains(row.AccountId))
            .ToList();
        var statements = (await db.Statements.AsNoTracking().ToListAsync(cancellationToken))
            .Where(row => ids.Contains(row.AccountId))
            .ToList();

        return rows.Select(row =>
        {
            var latest = snapshots.Where(item => item.AccountId == row.Id).OrderByDescending(item => item.Date).FirstOrDefault();
            var facts = statements.Where(item => item.AccountId == row.Id)
                .Select(item => new StatementFacts(item.StatementNumber, item.ClosingDate, item.OpeningBalance, item.ClosingBalance))
                .ToArray();
            var earliest = StatementContinuity.Earliest(facts);
            decimal? current = latest?.Balance ?? row.OpeningBalance;
            DateOnly? asOf = latest?.Date ?? row.OpeningDate;
            return new AccountListItemDto(
                row.Id,
                row.DisplayName,
                row.Institution,
                row.Type,
                row.MaskedNumber,
                row.OpeningBalance,
                row.OpeningDate,
                row.OwnerId,
                current,
                asOf,
                earliest?.OpeningBalance,
                StatementContinuity.Find(facts).Select(gap => gap.Notice).ToArray());
        }).ToArray();
    }
}
