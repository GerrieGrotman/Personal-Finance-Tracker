using System.Security.Cryptography;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Events;
using FinanceApp.Ledger.Domain.Statements;
using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Application.Slices.ImportStatement;

internal sealed class ImportStatementCommandHandler(
    IAccountRepository accounts,
    ITransactionRepository transactions,
    ICardRepository cards,
    IBalanceSnapshotRepository snapshots,
    IStatementRepository statements,
    IStatementFileStore files,
    IIntegrationEventOutbox outbox,
    IUnitOfWork unitOfWork,
    ICategorisationApi categorisation,
    ICategorisationQueries categories,
    IAllocationWriter allocations,
    ICurrentUser user,
    IClock clock,
    IIdGenerator ids,
    ICorrelationId correlation) : ICommandHandler<ImportStatementCommand, ImportStatementResult>
{
    private const int MaxFileBytes = 8 * 1024 * 1024;

    public async Task<Result<ImportStatementResult>> Handle(ImportStatementCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.GetAsync(new AccountId(command.AccountId), cancellationToken);
        if (account is null || account.OwnerId != user.Id)
        {
            return TransactionErrors.NotOwned;
        }

        var activeCards = await cards.ListActiveForAccountAsync(account.Id, cancellationToken);
        var drafted = new List<LedgerTransaction>();
        foreach (var row in command.Transactions)
        {
            var source = ParseSource(row.TimeSource);
            var recorded = LedgerTransaction.Record(
                new TransactionId(ids.NewGuid()),
                account.Id,
                account.OwnerId,
                row.Date,
                row.Time,
                source,
                row.Description,
                row.Amount,
                row.Balance);
            if (recorded.IsFailure)
            {
                return recorded.Error;
            }

            var (channel, cardId, last4) = CardAttribution.Resolve(row.Channel, row.CardLast4, activeCards);
            recorded.Value.Attribute(channel, cardId, last4, TransactionKinds.Parse(row.Kind));
            drafted.Add(recorded.Value);
        }

        StatementFileMeta? storedFile = null;
        if (command.ExistingFile is { } existingFile)
        {
            storedFile = new StatementFileMeta(
                existingFile.FileId,
                existingFile.FileName,
                existingFile.ContentType,
                existingFile.SizeBytes,
                existingFile.Sha256 ?? "",
                clock.UtcNow,
                existingFile.Provider);
        }
        else if (!string.IsNullOrWhiteSpace(command.ContentBase64) || !string.IsNullOrWhiteSpace(command.FileName))
        {
            var prepared = await StoreFileAsync(command, account.Id.Value, cancellationToken);
            if (prepared.IsFailure)
            {
                return prepared.Error;
            }

            storedFile = prepared.Value;
        }

        var existing = await transactions.ExistingFingerprintsAsync(
            account.Id.Value,
            drafted.Select(item => item.Fingerprint).ToArray(),
            cancellationToken);
        var added = drafted.Where(item => !existing.Contains(item.Fingerprint)).ToList();
        foreach (var transaction in added)
        {
            await transactions.AddAsync(transaction, cancellationToken);
        }

        if (added.Count > 0)
        {
            var now = clock.UtcNow;
            await outbox.EnqueueAsync(new TransactionsRecordedEvent(
                ids.NewGuid(),
                now,
                correlation.Current,
                added.Select(item => new RecordedTransaction(item.Id.Value, item.AccountId.Value, item.Description, item.Amount.Amount)).ToArray()), cancellationToken);
        }

        Guid? statementId = null;
        if (Closing(command, drafted) is { } closing)
        {
            await snapshots.UpsertAsync(account.Id.Value, closing.Date, closing.Balance, SnapshotSource.Statement, cancellationToken);
            statementId = await statements.UpsertAsync(
                ids.NewGuid(),
                account.Id.Value,
                command.StatementNumber,
                closing.Date,
                command.OpeningBalance,
                closing.Balance,
                storedFile,
                cancellationToken);
        }
        else if (storedFile is not null)
        {
            return StatementErrors.HeaderRequired;
        }

        await unitOfWork.CommitAsync(cancellationToken);
        if (added.Count > 0)
        {
            await categorisation.ClassifyAsync(
                added.Select(item => new TransactionToClassify(item.Id.Value, item.AccountId.Value, item.Description, item.Amount.Amount)).ToArray(),
                cancellationToken);
        }

        await AllocateAsync(command, added, cancellationToken);
        var allocated = await CountAllocatedAsync(added, cancellationToken);
        return new ImportStatementResult(added.Count, drafted.Count - added.Count, statementId, allocated);
    }

    private async Task<int> AllocateAsync(ImportStatementCommand command, IReadOnlyList<LedgerTransaction> added, CancellationToken cancellationToken)
    {
        if (added.Count == 0)
        {
            return 0;
        }

        var catalogue = await categories.ListAsync(cancellationToken);
        var allocated = 0;
        foreach (var transaction in added)
        {
            var row = command.Transactions.FirstOrDefault(item =>
                item.Date == transaction.Moment.Date
                && item.Amount == transaction.Amount.Amount
                && string.Equals(item.Description, transaction.Description, StringComparison.Ordinal));
            if (row is null)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(row.WorkNote))
            {
                var loaded = await transactions.GetAsync(transaction.Id.Value, cancellationToken);
                if (loaded is not null)
                {
                    loaded.DescribeWork(loaded.StaffPayment, row.WorkNote);
                    await transactions.SaveAsync(loaded, cancellationToken);
                }
            }

            var categoryId = row.AccountingAccountId
                ?? catalogue.FirstOrDefault(item => string.Equals(item.Name, row.CategoryName, StringComparison.OrdinalIgnoreCase))?.CategoryId;
            if (categoryId is Guid id)
            {
                await allocations.AssignAsync(transaction.Id.Value, id, cancellationToken);
            }
        }

        return allocated;
    }

    private async Task<int> CountAllocatedAsync(IReadOnlyList<LedgerTransaction> added, CancellationToken cancellationToken)
    {
        var allocated = 0;
        foreach (var transaction in added)
        {
            var loaded = await transactions.GetAsync(transaction.Id.Value, cancellationToken);
            if (loaded?.CategoryId is Guid category && category != Guid.Parse("00000000-0000-0000-0000-0000000000a1"))
            {
                allocated++;
            }
        }

        return allocated;
    }

    private async Task<Result<StatementFileMeta>> StoreFileAsync(
        ImportStatementCommand command,
        Guid accountId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.FileName) || string.IsNullOrWhiteSpace(command.ContentBase64))
        {
            return StatementErrors.FileRequired;
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(command.ContentBase64);
        }
        catch (FormatException)
        {
            return StatementErrors.FileInvalid;
        }

        if (bytes.Length == 0)
        {
            return StatementErrors.FileRequired;
        }

        if (bytes.Length > MaxFileBytes)
        {
            return StatementErrors.FileTooLarge;
        }

        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var existing = await statements.FindByHashAsync(hash, cancellationToken);
        if (existing is not null)
        {
            return existing with { FileName = Path.GetFileName(command.FileName.Trim()), ContentType = ContentType(command.ContentType, command.FileName) };
        }

        if (!files.IsConfigured)
        {
            return new Error(StatementErrors.StoreNotConfigured.Code, files.NotConfiguredMessage);
        }

        var fileName = Path.GetFileName(command.FileName.Trim());
        var contentType = ContentType(command.ContentType, fileName);
        var year = command.ClosingDate?.Year ?? clock.UtcNow.Year;
        var folder = "statements/" + accountId.ToString("N") + "/" + year.ToString(System.Globalization.CultureInfo.InvariantCulture);
        await using var stream = new MemoryStream(bytes, writable: false);
        var saved = await files.SaveAsync(stream, folder, hash + "-" + fileName, contentType, cancellationToken);
        return new StatementFileMeta(saved.FileId, fileName, contentType, saved.Size, hash, clock.UtcNow, saved.Provider);
    }

    private static string ContentType(string? supplied, string fileName)
    {
        if (!string.IsNullOrWhiteSpace(supplied))
        {
            return supplied.Trim();
        }

        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".csv" => "text/csv",
            ".txt" => "text/plain",
            _ => "application/octet-stream"
        };
    }

    private static (DateOnly Date, decimal Balance)? Closing(ImportStatementCommand command, IReadOnlyList<LedgerTransaction> drafted)
    {
        if (command.ClosingDate is DateOnly date && command.ClosingBalance is decimal balance)
        {
            return (date, balance);
        }

        if (drafted.Count == 0)
        {
            return null;
        }

        var latest = drafted.Max(item => item.Moment.Date);
        var row = drafted.Last(item => item.Moment.Date == latest);
        return (latest, row.Balance.Amount);
    }

    private static TimeSource ParseSource(string? source) => source?.Trim().ToLowerInvariant() switch
    {
        "statement" => TimeSource.Statement,
        "slipocr" or "slip" => TimeSource.SlipOcr,
        "email" => TimeSource.Email,
        "manual" => TimeSource.Manual,
        _ => TimeSource.Unknown
    };
}
