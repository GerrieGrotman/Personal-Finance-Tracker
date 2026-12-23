using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Ports;

internal sealed record CategoryFacts(Guid Id, string Name, string Bucket, string Group, string Kind, bool CountsInSpending, bool Farm, bool CapitalGains, bool Tax);

internal interface ICatalogue
{
    Task AddCategoryAsync(Category category, CancellationToken cancellationToken);
    Task<IReadOnlyList<CategoryFacts>> ListCategoriesAsync(CancellationToken cancellationToken);
    Task MarkMixedAsync(string token, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> MixedSuppliersAsync(CancellationToken cancellationToken);
    Task RememberChoiceAsync(Guid id, string token, Guid accountId, Guid transactionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<(string Token, Guid AccountId)>> ChoicesAsync(CancellationToken cancellationToken);
    Task AddAreaAsync(Area area, CancellationToken cancellationToken);
    Task<IReadOnlyList<(Guid Id, string Name)>> ListAreasAsync(CancellationToken cancellationToken);
    Task AddRuleAsync(MappingRule rule, CancellationToken cancellationToken);
    Task<MappingRule?> GetRuleAsync(RuleId id, CancellationToken cancellationToken);
    Task SaveRuleAsync(MappingRule rule, CancellationToken cancellationToken);
    Task<IReadOnlyList<MappingRule>> AutoRulesAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<MappingRule>> PendingAsync(CancellationToken cancellationToken);
    Task ClassifyAsync(Guid transactionId, Guid categoryId, CancellationToken cancellationToken);
    Task<bool> InboxContainsAsync(Guid eventId, string handler, CancellationToken cancellationToken);
    Task MarkInboxAsync(Guid eventId, string handler, CancellationToken cancellationToken);
    Task CommitAsync(CancellationToken cancellationToken);
}

internal interface ICatalogueOutbox
{
    Task EnqueueAsync(FinanceApp.BuildingBlocks.Contracts.IIntegrationEvent integrationEvent, CancellationToken cancellationToken);
}
