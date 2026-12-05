using ClosedXML.Excel;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Reporting.Adapters.Slices.ExportTransactions;
using FinanceApp.Reporting.Application.Slices.ExportTransactions;

namespace FinanceApp.Reporting.Adapters.IntegrationTests.Slices.ExportTransactions;

public class ExportTransactionsTests
{
    [Fact]
    public async Task The_workbook_includes_only_transactions_the_caller_may_see_and_leaves_unknown_time_blank()
    {
        var owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var ownAccount = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var privateAccount = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var ledger = new FakeLedger(
        [
            new TransactionExportRow(Guid.NewGuid(), ownAccount, owner, new DateOnly(2026, 10, 15), null, "Statement", "Corner Grocer", -80m, 1920m, null),
            new TransactionExportRow(Guid.NewGuid(), privateAccount, Guid.Parse("22222222-2222-2222-2222-222222222222"), new DateOnly(2026, 10, 16), new TimeOnly(9, 30), "SlipOcr", "Hidden shop", -10m, 100m, null)
        ]);
        var scope = AccessScope.Create(new UserId(owner), true, [Right.View], null, new Dictionary<Guid, AccountAccessLevel>());
        var handler = new ExportTransactionsQueryHandler(ledger);

        var file = await handler.Handle(new ExportTransactionsQuery(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31), null), scope, CancellationToken.None);

        using var workbook = new XLWorkbook(new MemoryStream(file.Content));
        var sheet = workbook.Worksheet("Transactions");
        Assert.Equal("Corner Grocer", sheet.Cell(2, 4).GetString());
        Assert.Equal("", sheet.Cell(2, 2).GetString());
        Assert.Equal("", sheet.Cell(3, 4).GetString());
    }

    private sealed class FakeLedger(IReadOnlyList<TransactionExportRow> rows) : ILedgerQueries
    {
        public Task<IReadOnlyList<TransactionExportRow>> ExportAsync(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess, DateOnly from, DateOnly to, string? text, CancellationToken cancellationToken) =>
            Task.FromResult(rows);
    }
}
