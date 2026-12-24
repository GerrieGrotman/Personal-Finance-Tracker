using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Reporting.Application.Slices.ExportPreset;

namespace FinanceApp.Reporting.Adapters.Slices.ExportPreset;

internal sealed class ExportPresetQueryHandler(ILedgerQueries ledger, ICategorisationQueries categories)
    : IScopedQueryHandler<ExportPresetQuery, PresetFile>
{
    public async Task<PresetFile> Handle(ExportPresetQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var year = new TaxYear(query.TaxYear);
        var grants = scope.AccountGrants.ToDictionary(pair => pair.Key, pair => (int)pair.Value);
        var rows = await ledger.ReportSpendingRowsAsync(scope.UserId.Value, grants, year.Start, year.End, (int)AccountAccessLevel.Transactions, cancellationToken);
        var visible = scope.ApplyCategories(
            scope.ApplyTo(rows.AsQueryable(), row => row.AccountId, row => row.OwnerId, AccountAccessLevel.Transactions),
            row => row.CategoryId).ToList();
        if (query.Preset == "cgt")
        {
            var capital = (await categories.ListAsync(cancellationToken)).Where(item => item.CapitalGains || item.Bucket == "capital-gain").Select(item => item.CategoryId).ToHashSet();
            visible = visible.Where(row => row.CategoryId is Guid id && capital.Contains(id)).ToList();
        }

        var workbook = WorkbookFile.Base64(query.Preset == "cgt" ? "CGT proof" : "Tax year", sheet =>
        {
            string[] headers = query.Preset == "cgt"
                ? ["Date", "Description", "Amount", "Account", "Kind", "Work note"]
                : ["Date", "Description", "Amount", "Account", "Kind"];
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
                if (query.Preset == "cgt")
                {
                    sheet.Cell(index + 2, 6).Value = row.Note ?? row.WorkNote ?? "";
                }
            }
        });
        var name = query.Preset == "cgt" ? $"cgt-proof-{query.TaxYear}.xlsx" : $"tax-year-{query.TaxYear}.xlsx";
        return new PresetFile(Convert.FromBase64String(workbook), name);
    }
}
