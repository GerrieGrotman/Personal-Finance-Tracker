using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.ImportRules;
using FinanceApp.Categorisation.Domain.Rules;
using Xunit;

namespace FinanceApp.Categorisation.Application.Tests.Slices.ImportRules;

public class ImportRulesTests
{
    [Fact]
    public async Task Importing_the_same_rule_twice_skips_the_duplicate()
    {
        var category = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var catalogue = new FakeCatalogue(category);
        var handler = new ImportRulesCommandHandler(catalogue, new SequenceIds());
        var command = new ImportRulesCommand([new ImportRuleItem("Corner Grocer", category, null, "supplier", 40, "contains")]);

        var first = await handler.Handle(command, CancellationToken.None);
        var second = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(1, first.Value.ImportedCount);
        Assert.Equal(0, first.Value.SkippedCount);
        Assert.Equal(0, second.Value.ImportedCount);
        Assert.Equal(1, second.Value.SkippedCount);
        Assert.Single(catalogue.Rules);
    }

    [Fact]
    public async Task A_rule_without_a_pattern_is_rejected()
    {
        var validator = new ImportRulesValidator();
        var result = await validator.ValidateAsync(new ImportRulesCommand([new ImportRuleItem("", Guid.NewGuid(), null, null, null, null)]));
        Assert.False(result.IsValid);
    }

    private sealed class SequenceIds : IIdGenerator
    {
        public Guid NewGuid() => Guid.NewGuid();
    }

    private sealed class FakeCatalogue(Guid categoryId) : ICatalogue
    {
        public List<MappingRule> Rules { get; } = [];

        public Task AddCategoryAsync(Category category, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<CategoryFacts>> ListCategoriesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CategoryFacts>>([new CategoryFacts(categoryId, "Groceries", "", "Household", "expense", true, false, false, false)]);

        public Task MarkMixedAsync(string token, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<string>> MixedSuppliersAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);

        public Task RememberChoiceAsync(Guid id, string token, Guid accountId, Guid transactionId, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<(string Token, Guid AccountId)>> ChoicesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<(string Token, Guid AccountId)>>([]);

        public Task AddAreaAsync(Area area, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<(Guid Id, string Name)>> ListAreasAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<(Guid Id, string Name)>>([]);

        public Task AddRuleAsync(MappingRule rule, CancellationToken cancellationToken)
        {
            Rules.Add(rule);
            return Task.CompletedTask;
        }

        public Task<MappingRule?> GetRuleAsync(RuleId id, CancellationToken cancellationToken) =>
            Task.FromResult(Rules.SingleOrDefault(rule => rule.Id == id));

        public Task SaveRuleAsync(MappingRule rule, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<MappingRule>> AutoRulesAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<MappingRule>>(Rules.Where(rule => rule.AutoApplies).ToArray());

        public Task<IReadOnlyList<MappingRule>> PendingAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<MappingRule>>([]);

        public Task ClassifyAsync(Guid transactionId, Guid categoryId, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<bool> InboxContainsAsync(Guid eventId, string handler, CancellationToken cancellationToken) => Task.FromResult(false);

        public Task MarkInboxAsync(Guid eventId, string handler, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
