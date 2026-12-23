using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Reporting.Adapters.Slices.GetSpendingByCardMonth;
using FinanceApp.Reporting.Application.Slices.GetSpendingByCardMonth;

namespace FinanceApp.Reporting.Adapters.IntegrationTests.Slices.GetSpendingByCardMonth;

public class GetSpendingByCardMonthTests
{
    private static readonly Guid Owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Other = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid OwnAccount = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Shared = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid Hidden = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid CardId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid Farm = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public async Task Spending_keeps_a_totals_share_in_the_matrix_and_out_of_the_drill_down()
    {
        var rows = new List<ReportTransactionRow>
        {
            Row(OwnAccount, Owner, "Owner cheque", new DateOnly(2026, 10, 2), "Corner Grocer", -80m, "Card", CardId, "1001"),
            Row(OwnAccount, Owner, "Owner cheque", new DateOnly(2026, 10, 3), "Cash shop", -10m, "Cash", null, null),
            Row(Shared, Other, "Shared card", new DateOnly(2026, 10, 4), "Shared shop", -20m, "Card", CardId, "2002"),
            Row(Hidden, Other, "Private", new DateOnly(2026, 10, 5), "Hidden shop", -50m, "Card", CardId, "3003"),
            Row(OwnAccount, Owner, "Owner cheque", new DateOnly(2026, 10, 6), "Farm feed", -15m, "Card", CardId, "1001", Farm),
            Row(OwnAccount, Owner, "Owner cheque", new DateOnly(2026, 10, 7), "Interest", -12m, "Card", CardId, "1001", kind: "InterestCharged")
        };
        var handler = new GetSpendingByCardMonthQueryHandler(new FakeLedger(rows, []), new FakeCategories(), new FakeSlips());
        var scope = AccessScope.Create(
            new UserId(Owner),
            false,
            [Right.View],
            [Farm],
            new Dictionary<Guid, AccountAccessLevel> { [Shared] = AccountAccessLevel.Totals });

        var report = await handler.Handle(
            new GetSpendingByCardMonthQuery(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31), false, null, "card:" + CardId, "2026-10", true),
            scope,
            CancellationToken.None);

        Assert.Equal(110m, report.GrandTotal);
        Assert.Equal(-80m, Assert.Single(report.Details).Amount);
        Assert.NotNull(report.WorkbookBase64);
    }

    private static ReportTransactionRow Row(Guid account, Guid owner, string name, DateOnly date, string description, decimal amount, string channel, Guid? card, string? last4, Guid? category = null, string kind = "Other") =>
        new(Guid.NewGuid(), account, owner, name, new DateOnly(2026, 3, 1), date, description, amount, category, channel, card, last4, "Household card", kind);

    private sealed class FakeLedger(IReadOnlyList<ReportTransactionRow> rows, IReadOnlyList<AccountBalanceRow> accounts) : ILedgerQueries
    {
        public Task<IReadOnlyList<TransactionExportRow>> ExportAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, string? text, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TransactionExportRow>>([]);

        public Task<IReadOnlyList<ReportTransactionRow>> ReportTransactionsAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, int minimumAccess, CancellationToken cancellationToken) =>
            Task.FromResult(rows);

        public Task<IReadOnlyList<AccountBalanceRow>> AccountBalancesAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, CancellationToken cancellationToken) =>
            Task.FromResult(accounts);
    }

    private sealed class FakeCategories : ICategorisationQueries
    {
        public Task<IReadOnlyList<CategoryCatalogueItem>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CategoryCatalogueItem>>([new(Farm, "Farm feed", "farm")]);
    }

    private sealed class FakeSlips : IDocumentsQueries
    {
        public Task<IReadOnlyList<CashSlipLine>> CashLinesAsync(Guid ownerId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CashSlipLine>>([]);

        public Task<IReadOnlyList<RemainderSlipLine>> RemaindersAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<RemainderSlipLine>>([]);
    }
}
