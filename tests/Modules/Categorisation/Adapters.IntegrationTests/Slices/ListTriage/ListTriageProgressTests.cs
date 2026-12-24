using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Adapters.Slices.ListTriage;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.ListTriage;
using FinanceApp.Categorisation.Domain.Rules;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Categorisation.Adapters.IntegrationTests.Slices.ListTriage;

public class ListTriageProgressTests
{
    [Fact]
    public async Task A_partial_allocation_stays_in_triage_with_the_remaining_percent()
    {
        var owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var account = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var row = Row(account, owner, remaining: 60.00m, staff: true);
        var handler = new ListTriageQueryHandler(new FakeCatalogue(), new FakeLedger([row]), new FakeSlips());
        var scope = AccessScope.Create(new UserId(owner), false, [Right.EditCategory], null, new Dictionary<Guid, AccountAccessLevel> { [account] = AccountAccessLevel.Transactions }, seesAllCategories: true);

        var items = await handler.Handle(ListTriageQuery.Instance, scope, CancellationToken.None);

        var item = Assert.Single(items);
        Assert.Equal(40.00m, item.AllocatedPercent);
        Assert.Equal(60.00m, item.RemainingPercent);
        Assert.Contains("40% allocated", item.Reason, StringComparison.Ordinal);
        Assert.Contains("60% remaining", item.Reason, StringComparison.Ordinal);
        Assert.True(item.StaffPayment);
    }

    [Fact]
    public async Task A_full_allocation_leaves_triage()
    {
        var owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var account = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var row = Row(account, owner, remaining: 0.00m, staff: true);
        var handler = new ListTriageQueryHandler(new FakeCatalogue(), new FakeLedger([row]), new FakeSlips());
        var scope = AccessScope.Create(new UserId(owner), false, [Right.EditCategory], null, new Dictionary<Guid, AccountAccessLevel> { [account] = AccountAccessLevel.Transactions }, seesAllCategories: true);

        var items = await handler.Handle(ListTriageQuery.Instance, scope, CancellationToken.None);

        Assert.Empty(items);
    }

    private static ReportTransactionRow Row(Guid account, Guid owner, decimal remaining, bool staff) =>
        new(Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"), account, owner, "Owner cheque", new DateOnly(2026, 3, 1), new DateOnly(2026, 10, 15), "Yard crew wage", -100.00m, Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), "Unknown", null, null, null, "Other", staff, "Yard crew", RemainingPercent: remaining);

    private sealed class FakeLedger(IReadOnlyList<ReportTransactionRow> rows) : ILedgerQueries
    {
        public Task<IReadOnlyList<TransactionExportRow>> ExportAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, string? text, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TransactionExportRow>>([]);

        public Task<IReadOnlyList<ReportTransactionRow>> ReportTransactionsAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, int minimumAccess, CancellationToken cancellationToken) =>
            Task.FromResult(rows);
    }

    private sealed class FakeSlips : IDocumentsQueries
    {
        public Task<IReadOnlyList<CashSlipLine>> CashLinesAsync(Guid ownerId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CashSlipLine>>([]);

        public Task<IReadOnlyList<RemainderSlipLine>> RemaindersAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<RemainderSlipLine>>([]);
    }

    private sealed class FakeCatalogue : ICatalogue
    {
        public Task AddCategoryAsync(Category category, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyList<CategoryFacts>> ListCategoriesAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<CategoryFacts>>([]);
        public Task MarkMixedAsync(string token, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyList<string>> MixedSuppliersAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<string>>([]);
        public Task RememberChoiceAsync(Guid id, string token, Guid accountId, Guid transactionId, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyList<(string Token, Guid AccountId)>> ChoicesAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<(string Token, Guid AccountId)>>([]);
        public Task AddAreaAsync(Area area, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyList<(Guid Id, string Name)>> ListAreasAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<(Guid Id, string Name)>>([]);
        public Task AddRuleAsync(MappingRule rule, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<MappingRule?> GetRuleAsync(RuleId id, CancellationToken cancellationToken) => Task.FromResult<MappingRule?>(null);
        public Task SaveRuleAsync(MappingRule rule, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyList<MappingRule>> AutoRulesAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<MappingRule>>([]);
        public Task<IReadOnlyList<MappingRule>> PendingAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<MappingRule>>([]);
        public Task ClassifyAsync(Guid transactionId, Guid categoryId, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<bool> InboxContainsAsync(Guid eventId, string handler, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task MarkInboxAsync(Guid eventId, string handler, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
