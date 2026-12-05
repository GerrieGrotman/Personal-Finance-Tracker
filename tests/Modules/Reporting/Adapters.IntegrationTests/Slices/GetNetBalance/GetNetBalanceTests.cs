using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Reporting.Adapters.Slices.GetNetBalance;
using FinanceApp.Reporting.Application.Slices.GetNetBalance;

namespace FinanceApp.Reporting.Adapters.IntegrationTests.Slices.GetNetBalance;

public class GetNetBalanceTests
{
    [Fact]
    public async Task Net_balance_sums_visible_accounts_and_ignores_a_private_one()
    {
        var owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var other = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var cheque = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var card = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var hidden = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var balances = new List<AccountBalanceRow>
        {
            new(cheque, owner, "Owner cheque", new DateOnly(2026, 3, 1), 2000m, [new SnapshotPoint(new DateOnly(2026, 10, 31), 1500m, "Statement")]),
            new(card, owner, "Owner card", new DateOnly(2026, 3, 1), 0m, [new SnapshotPoint(new DateOnly(2026, 10, 31), -6000m, "Statement")]),
            new(hidden, other, "Private", new DateOnly(2026, 3, 1), 9000m, [])
        };
        var handler = new GetNetBalanceQueryHandler(new FakeLedger(balances));
        var scope = AccessScope.Create(new UserId(owner), false, [Right.View], [], new Dictionary<Guid, AccountAccessLevel>());

        var report = await handler.Handle(new GetNetBalanceQuery(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31), null, true), scope, CancellationToken.None);

        Assert.Equal(-4500m, report.Household);
        Assert.Equal(-4500m, Assert.Single(report.Owners).Balance);
        Assert.Equal(-4500m, Assert.Single(report.Trend).Balance);
        Assert.NotNull(report.WorkbookBase64);
    }

    private sealed class FakeLedger(IReadOnlyList<AccountBalanceRow> accounts) : ILedgerQueries
    {
        public Task<IReadOnlyList<TransactionExportRow>> ExportAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, string? text, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TransactionExportRow>>([]);

        public Task<IReadOnlyList<ReportTransactionRow>> ReportTransactionsAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, int minimumAccess, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ReportTransactionRow>>([]);

        public Task<IReadOnlyList<AccountBalanceRow>> AccountBalancesAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, CancellationToken cancellationToken) =>
            Task.FromResult(accounts);
    }
}
