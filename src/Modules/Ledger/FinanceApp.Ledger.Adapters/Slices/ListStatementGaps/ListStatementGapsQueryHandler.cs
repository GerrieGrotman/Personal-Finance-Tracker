using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Application.Slices.ListStatementGaps;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Ledger.Domain.Statements;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Slices.ListStatementGaps;

internal sealed class ListStatementGapsQueryHandler(LedgerDbContext db)
    : IScopedQueryHandler<ListStatementGapsQuery, IReadOnlyList<StatementGapDto>>
{
    public async Task<IReadOnlyList<StatementGapDto>> Handle(ListStatementGapsQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var accounts = scope.ApplyTo(db.Accounts.AsNoTracking(), row => row.Id, row => row.OwnerId);
        if (query.AccountId is Guid accountId)
        {
            accounts = accounts.Where(row => row.Id == accountId);
        }

        var rows = await accounts.OrderBy(row => row.DisplayName).ToListAsync(cancellationToken);
        var ids = rows.Select(row => row.Id).ToHashSet();
        var statements = (await db.Statements.AsNoTracking().ToListAsync(cancellationToken))
            .Where(row => ids.Contains(row.AccountId))
            .ToList();
        var snapshots = (await db.BalanceSnapshots.AsNoTracking().ToListAsync(cancellationToken))
            .Where(row => ids.Contains(row.AccountId))
            .ToList();

        return rows.Select(row =>
        {
            var facts = statements.Where(item => item.AccountId == row.Id)
                .Select(item => new StatementFacts(item.StatementNumber, item.ClosingDate, item.OpeningBalance, item.ClosingBalance))
                .ToArray();
            var latest = snapshots.Where(item => item.AccountId == row.Id).OrderByDescending(item => item.Date).FirstOrDefault();
            return new StatementGapDto(
                row.Id,
                row.DisplayName,
                StatementContinuity.Find(facts).Select(gap => gap.Notice).ToArray(),
                StatementContinuity.Earliest(facts)?.OpeningBalance,
                latest?.Balance ?? row.OpeningBalance,
                latest?.Date ?? row.OpeningDate);
        }).ToArray();
    }
}
