using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Application.Slices.DownloadStatement;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Slices.DownloadStatement;

internal sealed class DownloadStatementQueryHandler(LedgerDbContext db, IStatementFileStore files)
    : IScopedQueryHandler<DownloadStatementQuery, DownloadStatementResult?>
{
    public async Task<DownloadStatementResult?> Handle(DownloadStatementQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var visible = scope.ApplyTo(db.Accounts.AsNoTracking(), accountColumn: row => row.Id, ownerColumn: row => row.OwnerId);
        var accountIds = (await visible.Select(row => new { row.Id, row.OwnerId }).ToListAsync(cancellationToken))
            .Where(row => row.OwnerId == scope.UserId.Value
                || (scope.AccountGrants.TryGetValue(row.Id, out var level) && (int)level >= 2))
            .Select(row => row.Id)
            .ToHashSet();
        var statement = (await db.Statements.AsNoTracking().ToListAsync(cancellationToken))
            .FirstOrDefault(row => row.Id == query.StatementId && accountIds.Contains(row.AccountId));
        if (statement is null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(statement.FileId))
        {
            return new DownloadStatementResult("missing", null, statement.FileName, statement.ContentType);
        }

        if (!files.IsConfigured)
        {
            throw new InvalidOperationException(files.NotConfiguredMessage);
        }

        var opened = await files.OpenAsync(statement.FileId, cancellationToken);
        if (opened is null)
        {
            return new DownloadStatementResult("missing", null, statement.FileName, statement.ContentType);
        }

        return new DownloadStatementResult(
            "ok",
            opened.Bytes,
            statement.FileName ?? "statement.bin",
            statement.ContentType ?? opened.ContentType);
    }
}
