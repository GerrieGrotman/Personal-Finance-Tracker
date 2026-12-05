using ClosedXML.Excel;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Reporting.Application.Slices.ExportTransactions;

namespace FinanceApp.Reporting.Adapters.Slices.ExportTransactions;

internal sealed class ExportTransactionsQueryHandler(ILedgerQueries ledger)
    : IScopedQueryHandler<ExportTransactionsQuery, ExportFile>
{
    public async Task<ExportFile> Handle(ExportTransactionsQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var grants = scope.AccountGrants.ToDictionary(pair => pair.Key, pair => (int)pair.Value);
        var rows = await ledger.ExportAsync(scope.UserId.Value, grants, query.From, query.To, query.Text, cancellationToken);
        var visible = scope.ApplyCategories(
            scope.ApplyTo(
                rows.AsQueryable(),
                accountColumn: row => row.AccountId,
                ownerColumn: row => row.OwnerId,
                minimum: AccountAccessLevel.Transactions),
            row => row.CategoryId).ToList();

        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Transactions");
        string[] headers = ["Date", "Time", "Time source", "Description", "Amount", "Balance", "Account"];
        for (var column = 0; column < headers.Length; column++)
        {
            sheet.Cell(1, column + 1).Value = headers[column];
        }

        for (var index = 0; index < visible.Count; index++)
        {
            var row = visible[index];
            sheet.Cell(index + 2, 1).Value = row.Date.ToString("yyyy-MM-dd");
            sheet.Cell(index + 2, 2).Value = row.Time?.ToString("HH:mm") ?? "";
            sheet.Cell(index + 2, 3).Value = row.Time is null ? "" : row.TimeSource;
            sheet.Cell(index + 2, 4).Value = row.Description;
            sheet.Cell(index + 2, 5).Value = row.Amount;
            sheet.Cell(index + 2, 6).Value = row.Balance;
            sheet.Cell(index + 2, 7).Value = row.AccountId.ToString();
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return new ExportFile(stream.ToArray(), "transactions.xlsx");
    }
}
