using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Slices.ImportRules;

internal sealed class ImportRulesCommandHandler(ICatalogue catalogue, IIdGenerator ids) : ICommandHandler<ImportRulesCommand, ImportRulesResult>
{
    public async Task<Result<ImportRulesResult>> Handle(ImportRulesCommand command, CancellationToken cancellationToken)
    {
        var categories = await catalogue.ListCategoriesAsync(cancellationToken);
        var existing = await catalogue.AutoRulesAsync(cancellationToken);
        var imported = 0;
        var skipped = 0;
        foreach (var item in command.Rules)
        {
            var categoryId = Resolve(item, categories);
            if (categoryId is null)
            {
                return CatalogueErrors.NameRequired;
            }

            var level = string.Equals(item.MatchType, "item", StringComparison.OrdinalIgnoreCase) ? RuleLevel.Item : RuleLevel.Supplier;
            if (existing.Any(rule => rule.CategoryId.Value == categoryId && string.Equals(rule.Token, item.Pattern.Trim(), StringComparison.OrdinalIgnoreCase) && rule.Level == level))
            {
                skipped++;
                continue;
            }

            var rule = MappingRule.Propose(new RuleId(ids.NewGuid()), item.Pattern, new CategoryId(categoryId.Value), item.Priority ?? 50, RuleSource.Rule, level, RuleMatchModes.Parse(item.MatchMode));
            if (rule.IsFailure)
            {
                return rule.Error;
            }

            await catalogue.AddRuleAsync(rule.Value, cancellationToken);
            imported++;
        }

        await catalogue.CommitAsync(cancellationToken);
        return new ImportRulesResult(imported, skipped);
    }

    private static Guid? Resolve(ImportRuleItem item, IReadOnlyList<CategoryFacts> categories)
    {
        if (item.AccountingAccountId is Guid id && categories.Any(category => category.Id == id))
        {
            return id;
        }

        if (string.IsNullOrWhiteSpace(item.CategoryName))
        {
            return null;
        }

        return categories.FirstOrDefault(category => string.Equals(category.Name, item.CategoryName.Trim(), StringComparison.OrdinalIgnoreCase))?.Id;
    }
}
