using ClosedXML.Excel;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Reporting.Adapters.Slices.ExportPreset;
using FinanceApp.Reporting.Application.Slices.ExportPreset;

namespace FinanceApp.Reporting.Adapters.IntegrationTests.Slices.ExportPreset;

public class ExportPresetTests
{
    [Fact]
    public async Task Cgt_proof_keeps_only_capital_gain_rows_inside_the_tax_year()
    {
        var owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var account = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var gain = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var rows = new List<ReportTransactionRow>
        {
            Move(account, owner, new DateOnly(2026, 6, 1), 400m, gain, "Farm improvement"),
            Move(account, owner, new DateOnly(2026, 6, 2), -20m, null, "Grocer"),
            Move(account, owner, new DateOnly(2026, 2, 1), 900m, gain, "Before the year")
        };
        var handler = new ExportPresetQueryHandler(new FakeLedger(rows), new FakeCategories(gain));
        var scope = AccessScope.Create(new UserId(owner), false, [Right.View], [gain], new Dictionary<Guid, AccountAccessLevel>());

        var file = await handler.Handle(new ExportPresetQuery("cgt", 2027), scope, CancellationToken.None);

        using var book = new XLWorkbook(new MemoryStream(file.Content));
        var sheet = book.Worksheet(1);
        Assert.Equal("Farm improvement", sheet.Cell(2, 2).GetString());
        Assert.Equal("", sheet.Cell(3, 2).GetString());
        Assert.Equal("cgt-proof-2027.xlsx", file.FileName);
    }

    [Fact]
    public async Task Cgt_proof_includes_the_allocation_work_note()
    {
        var owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var account = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var gain = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var rows = new List<ReportTransactionRow>
        {
            Move(account, owner, new DateOnly(2026, 6, 1), -40.00m, gain, "Yard crew wage") with { Note = "Built a wall" }
        };
        var handler = new ExportPresetQueryHandler(new FakeLedger(rows), new FakeCategories(gain));
        var scope = AccessScope.Create(new UserId(owner), false, [Right.View], [gain], new Dictionary<Guid, AccountAccessLevel>(), seesAllCategories: true);

        var file = await handler.Handle(new ExportPresetQuery("cgt", 2027), scope, CancellationToken.None);

        using var book = new XLWorkbook(new MemoryStream(file.Content));
        var sheet = book.Worksheet(1);
        Assert.Equal("Work note", sheet.Cell(1, 6).GetString());
        Assert.Equal("Built a wall", sheet.Cell(2, 6).GetString());
        Assert.Equal(-40.00, sheet.Cell(2, 3).GetDouble());
    }

    private static ReportTransactionRow Move(Guid account, Guid owner, DateOnly date, decimal amount, Guid? category, string description) =>
        new(Guid.NewGuid(), account, owner, "Owner cheque", new DateOnly(2026, 3, 1), date, description, amount, category, "Unknown", null, null, null, "Other");

    private sealed class FakeLedger(IReadOnlyList<ReportTransactionRow> rows) : ILedgerQueries
    {
        public Task<IReadOnlyList<TransactionExportRow>> ExportAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, string? text, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TransactionExportRow>>([]);

        public Task<IReadOnlyList<ReportTransactionRow>> ReportTransactionsAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, int minimumAccess, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ReportTransactionRow>>(rows.Where(row => row.Date >= from && row.Date <= to).ToArray());

        public Task<IReadOnlyList<AccountBalanceRow>> AccountBalancesAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AccountBalanceRow>>([]);
    }

    private sealed class FakeCategories(Guid gain) : ICategorisationQueries
    {
        public Task<IReadOnlyList<CategoryCatalogueItem>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CategoryCatalogueItem>>([new(gain, "Improvements", "capital-gain")]);
    }
}
