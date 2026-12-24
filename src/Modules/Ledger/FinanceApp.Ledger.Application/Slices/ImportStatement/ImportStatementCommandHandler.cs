using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Contracts.Events;
using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Application.Slices.ImportStatement;

internal sealed class ImportStatementCommandHandler(
    IAccountRepository accounts,
    ITransactionRepository transactions,
    ICardRepository cards,
    IBalanceSnapshotRepository snapshots,
    IStatementRepository statements,
    IIntegrationEventOutbox outbox,
    IUnitOfWork unitOfWork,
    ICategorisationApi categorisation,
    ICurrentUser user,
    IClock clock,
    IIdGenerator ids,
    ICorrelationId correlation) : ICommandHandler<ImportStatementCommand, ImportStatementResult>
{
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

        if (Closing(command, drafted) is { } closing)
        {
            await snapshots.UpsertAsync(account.Id.Value, closing.Date, closing.Balance, SnapshotSource.Statement, cancellationToken);
            await statements.UpsertAsync(
                ids.NewGuid(),
                account.Id.Value,
                command.StatementNumber,
                closing.Date,
                command.OpeningBalance,
                closing.Balance,
                cancellationToken);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        if (added.Count > 0)
        {
            await categorisation.ClassifyAsync(
                added.Select(item => new TransactionToClassify(item.Id.Value, item.AccountId.Value, item.Description, item.Amount.Amount)).ToArray(),
                cancellationToken);
        }

        return new ImportStatementResult(added.Count, drafted.Count - added.Count);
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
