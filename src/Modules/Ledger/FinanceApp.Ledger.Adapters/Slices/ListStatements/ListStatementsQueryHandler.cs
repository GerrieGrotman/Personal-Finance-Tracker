using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Application.Slices.ListStatements;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Slices.ListStatements;

internal sealed class ListStatementsQueryHandler(LedgerDbContext db)
    : IScopedQueryHandler<ListStatementsQuery, IReadOnlyList<StatementListItemDto>>
{
    public async Task<IReadOnlyList<StatementListItemDto>> Handle(ListStatementsQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var accounts = scope.ApplyTo(db.Accounts.AsNoTracking(), accountColumn: row => row.Id, ownerColumn: row => row.OwnerId);
        if (query.AccountId is Guid accountId)
        {
            accounts = accounts.Where(row => row.Id == accountId);
        }

        var visible = (await accounts.Select(row => new { row.Id, row.DisplayName, row.OwnerId }).ToListAsync(cancellationToken))
            .Where(row => row.OwnerId == scope.UserId.Value
                || (scope.AccountGrants.TryGetValue(row.Id, out var level) && (int)level >= 2))
            .ToList();
        var ids = visible.Select(row => row.Id).ToHashSet();
        var names = visible.ToDictionary(row => row.Id, row => row.DisplayName);
        var statements = (await db.Statements.AsNoTracking().ToListAsync(cancellationToken))
            .Where(row => ids.Contains(row.AccountId))
            .OrderByDescending(row => row.ClosingDate)
            .ThenByDescending(row => row.StatementNumber)
            .ToList();

        return statements.Select(row => new StatementListItemDto(
            row.Id,
            row.AccountId,
            names[row.AccountId],
            row.StatementNumber,
            row.ClosingDate,
            row.OpeningBalance,
            row.ClosingBalance,
            !string.IsNullOrWhiteSpace(row.FileId),
            row.FileName,
            row.ContentType,
            row.ByteSize)).ToArray();
    }
}
