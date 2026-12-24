using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Reporting.Adapters.Slices.GetCgtProof;
using FinanceApp.Reporting.Application.Slices.GetCgtProof;

namespace FinanceApp.Reporting.Adapters.IntegrationTests.Slices.GetCgtProof;

public class GetCgtProofTests
{
    private static readonly Guid Owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Account = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Home = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid Transaction = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid Slip = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid Loose = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");

    [Fact]
    public async Task Cgt_proof_returns_positive_costs_tax_year_bounds_and_slip_links()
    {
        var handler = new GetCgtProofQueryHandler(new FakeLedger(), new FakeCategories(), new FakeSlips());
        var scope = AccessScope.Create(new UserId(Owner), false, [Right.View], null, new Dictionary<Guid, AccountAccessLevel> { [Account] = AccountAccessLevel.Transactions }, seesAllCategories: true);

        var report = await handler.Handle(new GetCgtProofQuery(2026, false), scope, CancellationToken.None);

        Assert.Equal(new DateOnly(2025, 3, 1), report.From);
        Assert.Equal(new DateOnly(2026, 2, 28), report.To);
        Assert.Equal(1, report.ItemCount);
        Assert.Equal(250m, report.Total);
        Assert.Equal(250m, report.Items[0].Amount);
        Assert.Equal("Roof repair", report.Items[0].Supplier);
        Assert.Equal("https://example.test/slips/linked", Assert.Single(report.Items[0].Slips).Link);
        Assert.Equal("https://example.test/slips/loose", Assert.Single(report.StandaloneSlips).Link);
        Assert.Null(report.WorkbookBase64);
    }

    [Fact]
    public async Task A_hidden_account_does_not_appear_in_cgt_proof()
    {
        var handler = new GetCgtProofQueryHandler(new FakeLedger(), new FakeCategories(), new FakeSlips());
        var scope = AccessScope.Create(new UserId(Owner), false, [Right.View], null, new Dictionary<Guid, AccountAccessLevel>());

        var report = await handler.Handle(new GetCgtProofQuery(2026, false), scope, CancellationToken.None);

        Assert.Equal(0, report.ItemCount);
    }

    private sealed class FakeCategories : ICategorisationQueries
    {
        public Task<IReadOnlyList<CategoryCatalogueItem>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CategoryCatalogueItem>>([
                new CategoryCatalogueItem(Home, "Home improvements", "capital-gain", "Home improvements", "expense", false, false, true, false)
            ]);
    }

    private sealed class FakeLedger : ILedgerQueries
    {
        public Task<IReadOnlyList<TransactionExportRow>> ExportAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, string? text, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TransactionExportRow>>([]);

        public Task<IReadOnlyList<ReportTransactionRow>> ReportSpendingRowsAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, int minimumAccess, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ReportTransactionRow>>(new ReportTransactionRow[]
            {
                new(Transaction, Account, Owner, "Owner cheque", new DateOnly(2025, 3, 1), new DateOnly(2025, 6, 2), "Roof repair", -250m, Home, "Eft", null, null, null, "Other", WorkNote: "west wall"),
                new(Guid.NewGuid(), Account, Owner, "Owner cheque", new DateOnly(2025, 3, 1), new DateOnly(2026, 6, 2), "Later repair", -10m, Home, "Eft", null, null, null, "Other")
            }.Where(row => row.Date >= from && row.Date <= to).ToArray());
    }

    private sealed class FakeSlips : IDocumentsQueries
    {
        public Task<IReadOnlyList<CashSlipLine>> CashLinesAsync(Guid ownerId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CashSlipLine>>([]);

        public Task<IReadOnlyList<RemainderSlipLine>> RemaindersAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<RemainderSlipLine>>([]);

        public Task<IReadOnlyList<SlipReferenceRow>> ReferencesAsync(Guid ownerId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SlipReferenceRow>>([
                new SlipReferenceRow(Slip, Owner, new DateOnly(2025, 6, 2), "linked.pdf", "https://example.test/slips/linked", null, "capital-gain", Transaction),
                new SlipReferenceRow(Loose, Owner, new DateOnly(2025, 7, 1), "loose.pdf", "https://example.test/slips/loose", "/slips/loose.pdf", "capital-gain", null)
            ]);
    }
}
