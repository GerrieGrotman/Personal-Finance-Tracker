using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Categorisation.Contracts.Events;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Adapters;

internal sealed class RulesCategorisationApi(ICatalogue catalogue, IClock clock, IIdGenerator ids, IClassificationDecidedHandler ledger) : ICategorisationApi
{
    public async Task ClassifyAsync(IReadOnlyList<TransactionToClassify> rows, CancellationToken cancellationToken)
    {
        var rules = await catalogue.AutoRulesAsync(cancellationToken);
        var mixed = await catalogue.MixedSuppliersAsync(cancellationToken);
        var choices = await catalogue.ChoicesAsync(cancellationToken);
        var decisions = new List<ClassificationDecidedEvent>();
        foreach (var row in rows)
        {
            var match = RuleBook.Decide(row.Description, rules, mixed, choices).Rule;
            if (match is not null)
            {
                await catalogue.ClassifyAsync(row.TransactionId, match.CategoryId.Value, cancellationToken);
                decisions.Add(new ClassificationDecidedEvent(ids.NewGuid(), clock.UtcNow, row.TransactionId, row.TransactionId, match.CategoryId.Value, match.Version));
            }
        }

        await catalogue.CommitAsync(cancellationToken);
        foreach (var decision in decisions)
        {
            await ledger.HandleAsync(decision, cancellationToken);
        }
    }

    public async Task ProposeItemRuleAsync(string token, Guid chartId, CancellationToken cancellationToken)
    {
        var rule = MappingRule.Propose(new RuleId(ids.NewGuid()), token, new CategoryId(chartId), 10, RuleSource.Learned, RuleLevel.Item);
        if (rule.IsFailure)
        {
            return;
        }

        await catalogue.AddRuleAsync(rule.Value, cancellationToken);
        await catalogue.CommitAsync(cancellationToken);
    }
}
