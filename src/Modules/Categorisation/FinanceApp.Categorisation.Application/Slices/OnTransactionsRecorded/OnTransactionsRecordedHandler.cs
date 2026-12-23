using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Contracts.Events;
using FinanceApp.Categorisation.Domain.Rules;
using FinanceApp.Ledger.Contracts.Events;

namespace FinanceApp.Categorisation.Application.Slices.OnTransactionsRecorded;

internal sealed class OnTransactionsRecordedHandler(
    ICatalogue catalogue,
    IClock clock,
    IIdGenerator ids,
    IClassificationDecidedHandler ledger)
{
    public const string Name = "OnTransactionsRecorded";

    public async Task Handle(TransactionsRecordedEvent integrationEvent, CancellationToken cancellationToken)
    {
        if (await catalogue.InboxContainsAsync(integrationEvent.EventId, Name, cancellationToken))
        {
            return;
        }

        var rules = await catalogue.AutoRulesAsync(cancellationToken);
        var mixed = await catalogue.MixedSuppliersAsync(cancellationToken);
        var choices = await catalogue.ChoicesAsync(cancellationToken);
        var decisions = new List<ClassificationDecidedEvent>();
        foreach (var row in integrationEvent.Transactions)
        {
            var match = RuleBook.Decide(row.Description, rules, mixed, choices).Rule;
            if (match is not null)
            {
                await catalogue.ClassifyAsync(row.TransactionId, match.CategoryId.Value, cancellationToken);
                decisions.Add(new ClassificationDecidedEvent(ids.NewGuid(), clock.UtcNow, integrationEvent.CorrelationId, row.TransactionId, match.CategoryId.Value, match.Version));
            }
        }

        await catalogue.MarkInboxAsync(integrationEvent.EventId, Name, cancellationToken);
        await catalogue.CommitAsync(cancellationToken);
        foreach (var decision in decisions)
        {
            await ledger.HandleAsync(decision, cancellationToken);
        }
    }
}
