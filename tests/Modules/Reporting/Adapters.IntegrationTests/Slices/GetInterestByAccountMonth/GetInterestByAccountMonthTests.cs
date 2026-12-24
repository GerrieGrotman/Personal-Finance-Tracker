using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Reporting.Adapters.Slices.GetInterestByAccountMonth;
using FinanceApp.Reporting.Application.Slices.GetInterestByAccountMonth;

namespace FinanceApp.Reporting.Adapters.IntegrationTests.Slices.GetInterestByAccountMonth;

public class GetInterestByAccountMonthTests
{
    [Fact]
    public async Task Interest_is_net_of_rebates_and_a_missing_month_is_not_filed()
    {
        var account = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var rows = new List<ReportTransactionRow>
        {
            Move(account, owner, new DateOnly(2026, 3, 15), -100m, "InterestCharged"),
            Move(account, owner, new DateOnly(2026, 3, 20), 20m, "InterestRebate")
        };
        var balances = new List<AccountBalanceRow>
        {
            new(account, owner, "Owner card", new DateOnly(2026, 3, 1), 0m, [new SnapshotPoint(new DateOnly(2026, 3, 31), -80m, "Statement")])
        };
        var handler = new GetInterestByAccountMonthQueryHandler(new FakeLedger(rows, balances), new FakeCategories());
        var scope = AccessScope.Create(new UserId(owner), false, [Right.View], [], new Dictionary<Guid, AccountAccessLevel>());

        var report = await handler.Handle(
            new GetInterestByAccountMonthQuery(new DateOnly(2026, 2, 1), new DateOnly(2026, 4, 30), null, null, null, true, false, false),
            scope,
            CancellationToken.None);

        Assert.Equal(-80m, report.Net);
        Assert.Contains("Owner card", report.Headline);
        Assert.Equal("n/a", report.Rows[0].Cells[0].Text);
        Assert.Equal("-80.00", report.Rows[1].Cells[0].Text);
        Assert.Equal("not filed", report.Rows[2].Cells[0].Text);
        Assert.Contains(report.Insights, line => line.Contains("not filed", StringComparison.Ordinal));

        var open = await handler.Handle(
            new GetInterestByAccountMonthQuery(new DateOnly(2026, 2, 1), new DateOnly(2026, 4, 30), null, account, "2026-03", true, false, false),
            scope,
            CancellationToken.None);
        Assert.Equal(2, open.Details.Count);
    }

    [Fact]
    public async Task Interest_allocated_to_the_Interest_account_is_totalled_even_when_kind_is_other()
    {
        var account = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var interest = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var rows = new List<ReportTransactionRow>
        {
            new(Guid.NewGuid(), account, owner, "Owner cheque", new DateOnly(2026, 3, 1), new DateOnly(2026, 4, 2), "Interest charge", -40m, interest, "Eft", null, null, null, "Other"),
            new(Guid.NewGuid(), account, owner, "Owner cheque", new DateOnly(2026, 3, 1), new DateOnly(2026, 4, 8), "Interest received", 10m, interest, "Eft", null, null, null, "Other")
        };
        var balances = new List<AccountBalanceRow>
        {
            new(account, owner, "Owner cheque", new DateOnly(2026, 3, 1), 0m, [new SnapshotPoint(new DateOnly(2026, 4, 30), -30m, "Statement")])
        };
        var handler = new GetInterestByAccountMonthQueryHandler(new FakeLedger(rows, balances), new FakeCategories(interest));
        var scope = AccessScope.Create(new UserId(owner), false, [Right.View], [], new Dictionary<Guid, AccountAccessLevel>(), seesAllCategories: true);

        var report = await handler.Handle(
            new GetInterestByAccountMonthQuery(new DateOnly(2026, 4, 1), new DateOnly(2026, 4, 30), null, null, null, false, false, false),
            scope,
            CancellationToken.None);

        Assert.Equal(-30m, report.Net);
        Assert.Equal(-40m, report.Rows[0].Cells[0].Charged);
        Assert.Equal(10m, report.Rows[0].Cells[0].Received);
        Assert.DoesNotContain("No interest", report.Headline, StringComparison.Ordinal);
    }

    private static ReportTransactionRow Move(Guid account, Guid owner, DateOnly date, decimal amount, string kind) =>
        new(Guid.NewGuid(), account, owner, "Owner card", new DateOnly(2026, 3, 1), date, kind, amount, null, "Unknown", null, null, null, kind);

    private sealed class FakeLedger(IReadOnlyList<ReportTransactionRow> rows, IReadOnlyList<AccountBalanceRow> accounts) : ILedgerQueries
    {
        public Task<IReadOnlyList<TransactionExportRow>> ExportAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, string? text, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TransactionExportRow>>([]);

        public Task<IReadOnlyList<ReportTransactionRow>> ReportTransactionsAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, int minimumAccess, CancellationToken cancellationToken) =>
            Task.FromResult(rows);

        public Task<IReadOnlyList<AccountBalanceRow>> AccountBalancesAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, CancellationToken cancellationToken) =>
            Task.FromResult(accounts);
    }

    private sealed class FakeCategories(Guid? interest = null) : ICategorisationQueries
    {
        public Task<IReadOnlyList<CategoryCatalogueItem>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CategoryCatalogueItem>>(
                interest is Guid id ? [new CategoryCatalogueItem(id, "Interest", "", "Household")] : []);
    }
}
