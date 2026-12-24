using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Categorisation.Adapters.Persistence;

internal sealed class SqlCatalogue(CategorisationDbContext db) : ICatalogue
{
    public Task AddCategoryAsync(Category category, CancellationToken cancellationToken)
    {
        db.Categories.Add(new CategoryRow
        {
            Id = category.Id.Value,
            Name = category.Name,
            Bucket = category.Bucket,
            AccountGroup = category.Group,
            AccountType = category.AccountType,
            CountsInSpending = category.CountsInSpending,
            Farm = category.Farm,
            CapitalGains = category.CapitalGains,
            Tax = category.Tax
        });
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<CategoryFacts>> ListCategoriesAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Categories.AsNoTracking().OrderBy(row => row.Name).ToListAsync(cancellationToken);
        return rows.Select(row => new CategoryFacts(row.Id, row.Name, row.Bucket, row.AccountGroup, row.AccountType, row.CountsInSpending, row.Farm, row.CapitalGains, row.Tax)).ToArray();

    }

    public async Task MarkMixedAsync(string token, CancellationToken cancellationToken)
    {
        var normalised = token.Trim();
        if (!await db.MixedSuppliers.AnyAsync(row => row.Token == normalised, cancellationToken))
        {
            db.MixedSuppliers.Add(new MixedSupplierRow { Token = normalised });
        }
    }

    public async Task<IReadOnlyList<string>> MixedSuppliersAsync(CancellationToken cancellationToken) =>
        await db.MixedSuppliers.AsNoTracking().Select(row => row.Token).ToListAsync(cancellationToken);

    public Task RememberChoiceAsync(Guid id, string token, Guid accountId, Guid transactionId, CancellationToken cancellationToken)
    {
        db.AllocationChoices.Add(new AllocationChoiceRow { Id = id, Token = token.Trim(), AccountId = accountId, TransactionId = transactionId });
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<(string Token, Guid AccountId)>> ChoicesAsync(CancellationToken cancellationToken)
    {
        var rows = await db.AllocationChoices.AsNoTracking().ToListAsync(cancellationToken);
        return rows.Select(row => (row.Token, row.AccountId)).ToArray();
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
        return row is null ? null : Restore(row);
    }

    public async Task SaveRuleAsync(MappingRule rule, CancellationToken cancellationToken)
    {
        var row = await db.Rules.FirstAsync(item => item.Id == rule.Id.Value, cancellationToken);
        row.Source = (int)rule.Source;
        row.Token = rule.Token;
        row.Priority = rule.Priority;
        row.Version = rule.Version;
        row.Superseded = rule.Superseded;
        row.MatchMode = RuleMatchModes.Name(rule.MatchMode);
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
        MappingRule.Restore(new RuleId(row.Id), row.Token, new CategoryId(row.CategoryId), row.Priority, (RuleSource)row.Source, row.Version, row.Superseded, (RuleLevel)row.Level, RuleMatchModes.Parse(row.MatchMode));

    private static RuleRow Map(MappingRule rule) => new()
    {
        Id = rule.Id.Value,
        Token = rule.Token,
        CategoryId = rule.CategoryId.Value,
        Priority = rule.Priority,
        Source = (int)rule.Source,
        Version = rule.Version,
        Superseded = rule.Superseded,
        Level = (int)rule.Level,
        MatchMode = RuleMatchModes.Name(rule.MatchMode)
    };
}
