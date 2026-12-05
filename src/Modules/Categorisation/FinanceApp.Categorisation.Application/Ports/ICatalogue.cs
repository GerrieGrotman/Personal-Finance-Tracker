using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Ports;

internal interface ICatalogue
{
    Task AddCategoryAsync(Category category, CancellationToken cancellationToken);
    Task<IReadOnlyList<(Guid Id, string Name, string Bucket)>> ListCategoriesAsync(CancellationToken cancellationToken);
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
