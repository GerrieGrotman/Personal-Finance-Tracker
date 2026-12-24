using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Reporting.Application.Slices.GetCgtProof;

namespace FinanceApp.Reporting.Adapters.Slices.GetCgtProof;

internal sealed class GetCgtProofQueryHandler(ILedgerQueries ledger, ICategorisationQueries categories)
    : IScopedQueryHandler<GetCgtProofQuery, CgtProofReport>
{
    public async Task<CgtProofReport> Handle(GetCgtProofQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var year = new TaxYear(query.TaxYear);
        var grants = scope.AccountGrants.ToDictionary(pair => pair.Key, pair => (int)pair.Value);
        var catalogue = await categories.ListAsync(cancellationToken);
        var capital = catalogue.Where(item => item.CapitalGains || item.Bucket == "capital-gain").ToDictionary(item => item.CategoryId, item => item.Name);
        var rows = await ledger.ReportSpendingRowsAsync(scope.UserId.Value, grants, year.Start, year.End, (int)AccountAccessLevel.Transactions, cancellationToken);
        var visible = scope.ApplyCategories(
            scope.ApplyTo(rows.AsQueryable(), row => row.AccountId, row => row.OwnerId, AccountAccessLevel.Transactions),
            row => row.CategoryId)
            .Where(row => row.CategoryId != null && capital.ContainsKey(row.CategoryId.Value))
            .ToList();
        var items = visible.Select(row => new CgtProofItem(
            row.Date,
            row.Description,
            row.Amount,
            row.CategoryId is Guid id && capital.TryGetValue(id, out var name) ? name : "",
            row.Note ?? row.WorkNote)).ToArray();
        string? workbook = null;
        string? fileName = null;
        if (query.IncludeWorkbookBase64)
        {
            workbook = WorkbookFile.Base64("CGT proof", sheet =>
            {
                string[] headers = ["Date", "Description", "Amount", "Account", "Kind", "Work note"];
                for (var column = 0; column < headers.Length; column++)
                {
                    sheet.Cell(1, column + 1).Value = headers[column];
                }

                for (var index = 0; index < visible.Count; index++)
                {
                    var row = visible[index];
                    sheet.Cell(index + 2, 1).Value = row.Date.ToString("yyyy-MM-dd");
                    sheet.Cell(index + 2, 2).Value = row.Description;
                    sheet.Cell(index + 2, 3).Value = row.Amount;
                    sheet.Cell(index + 2, 4).Value = row.AccountName;
                    sheet.Cell(index + 2, 5).Value = row.Kind;
                    sheet.Cell(index + 2, 6).Value = row.Note ?? row.WorkNote ?? "";
                }
            });
            fileName = $"cgt-proof-{query.TaxYear}.xlsx";
        }

        return new CgtProofReport(query.TaxYear, items.Sum(item => item.Amount), items.Length, items, fileName, workbook);
    }
}
