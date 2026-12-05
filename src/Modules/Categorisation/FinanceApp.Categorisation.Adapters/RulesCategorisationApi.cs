using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Adapters;

internal sealed class RulesCategorisationApi(ICatalogue catalogue) : ICategorisationApi
{
    public async Task ClassifyAsync(IReadOnlyList<TransactionToClassify> rows, CancellationToken cancellationToken)
    {
        var rules = await catalogue.AutoRulesAsync(cancellationToken);
        foreach (var row in rows)
        {
            var match = RuleBook.Best(row.Description, rules);
            if (match is not null)
            {
                await catalogue.ClassifyAsync(row.TransactionId, match.CategoryId.Value, cancellationToken);
            }
        }

        await catalogue.CommitAsync(cancellationToken);
    }
}
