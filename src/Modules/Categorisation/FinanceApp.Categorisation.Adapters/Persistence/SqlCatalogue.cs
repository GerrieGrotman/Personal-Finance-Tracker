using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Categorisation.Adapters.Persistence;

internal sealed class SqlCatalogue(CategorisationDbContext db) : ICatalogue
{
    public Task AddCategoryAsync(Category category, CancellationToken cancellationToken)
    {
        db.Categories.Add(new CategoryRow { Id = category.Id.Value, Name = category.Name, Bucket = category.Bucket });
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<(Guid Id, string Name, string Bucket)>> ListCategoriesAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Categories.AsNoTracking().OrderBy(row => row.Name).ToListAsync(cancellationToken);
        return rows.Select(row => (row.Id, row.Name, row.Bucket)).ToArray();
    }

    public Task AddAreaAsync(Area area, CancellationToken cancellationToken)
    {
        db.Areas.Add(new AreaRow { Id = area.Id.Value, Name = area.Name });
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<(Guid Id, string Name)>> ListAreasAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Areas.AsNoTracking().OrderBy(row => row.Name).ToListAsync(cancellationToken);
        return rows.Select(row => (row.Id, row.Name)).ToArray();
    }

    public Task AddRuleAsync(MappingRule rule, CancellationToken cancellationToken)
    {
        db.Rules.Add(Map(rule));
        return Task.CompletedTask;
    }

    public async Task<MappingRule?> GetRuleAsync(RuleId id, CancellationToken cancellationToken)
    {
        var row = await db.Rules.FirstOrDefaultAsync(rule => rule.Id == id.Value, cancellationToken);
        return row is null ? null : MappingRule.Restore(new RuleId(row.Id), row.Token, new CategoryId(row.CategoryId), row.Priority, (RuleSource)row.Source, row.Version, row.Superseded);
    }

    public async Task SaveRuleAsync(MappingRule rule, CancellationToken cancellationToken)
    {
        var row = await db.Rules.FirstAsync(item => item.Id == rule.Id.Value, cancellationToken);
        row.Source = (int)rule.Source;
        row.Token = rule.Token;
        row.Priority = rule.Priority;
        row.Version = rule.Version;
        row.Superseded = rule.Superseded;
    }

    public async Task<IReadOnlyList<MappingRule>> AutoRulesAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Rules.AsNoTracking().Where(rule => !rule.Superseded && (rule.Source == (int)RuleSource.Rule || rule.Source == (int)RuleSource.Me)).ToListAsync(cancellationToken);
        return rows.Select(Restore).ToArray();
    }

    public async Task<IReadOnlyList<MappingRule>> PendingAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Rules.AsNoTracking().Where(rule => !rule.Superseded && (rule.Source == (int)RuleSource.Learned || rule.Source == (int)RuleSource.AiSuggested)).ToListAsync(cancellationToken);
        return rows.Select(Restore).ToArray();
    }

    public async Task ClassifyAsync(Guid transactionId, Guid categoryId, CancellationToken cancellationToken)
    {
        var existing = await db.Classifications.FirstOrDefaultAsync(row => row.TransactionId == transactionId, cancellationToken);
        if (existing is not null)
        {
            return;
        }

        db.Classifications.Add(new ClassificationRow { TransactionId = transactionId, CategoryId = categoryId, Source = (int)RuleSource.Rule });
    }

    public Task<bool> InboxContainsAsync(Guid eventId, string handler, CancellationToken cancellationToken) =>
        db.Inbox.AnyAsync(row => row.EventId == eventId && row.Handler == handler, cancellationToken);

    public Task MarkInboxAsync(Guid eventId, string handler, CancellationToken cancellationToken)
    {
        db.Inbox.Add(new InboxRow { EventId = eventId, Handler = handler });
        return Task.CompletedTask;
    }

    public Task CommitAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    private static MappingRule Restore(RuleRow row) =>
        MappingRule.Restore(new RuleId(row.Id), row.Token, new CategoryId(row.CategoryId), row.Priority, (RuleSource)row.Source, row.Version, row.Superseded);

    private static RuleRow Map(MappingRule rule) => new()
    {
        Id = rule.Id.Value,
        Token = rule.Token,
        CategoryId = rule.CategoryId.Value,
        Priority = rule.Priority,
        Source = (int)rule.Source,
        Version = rule.Version,
        Superseded = rule.Superseded
    };
}
