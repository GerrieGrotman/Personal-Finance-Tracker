using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Reporting.Application.Slices.GetCgtProof;

namespace FinanceApp.Reporting.Adapters.Slices.GetCgtProof;

internal sealed class GetCgtProofQueryHandler(ILedgerQueries ledger, ICategorisationQueries categories, IDocumentsQueries slips)
    : IScopedQueryHandler<GetCgtProofQuery, CgtProofReport>
{
    private static readonly DateOnly Undated = new(2000, 1, 1);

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
        var references = await slips.ReferencesAsync(scope.UserId.Value, cancellationToken);
        var items = visible.Select(row => new CgtProofItem(
            row.Date,
            row.Description,
            Cost(row.Amount),
            row.CategoryId is Guid id && capital.TryGetValue(id, out var name) ? name : "",
            row.Note ?? row.WorkNote,
            references.Where(slip => slip.TransactionId == row.TransactionId).Select(ToRef).ToArray())).ToArray();
        var standalone = references
            .Where(slip => slip.TransactionId is null
                && string.Equals(slip.Bucket, "capital-gain", StringComparison.OrdinalIgnoreCase)
                && (slip.Date == Undated || year.Contains(slip.Date)))
            .Select(ToRef)
            .ToArray();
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
                    sheet.Cell(index + 2, 3).Value = Cost(row.Amount);
                    sheet.Cell(index + 2, 4).Value = row.AccountName;
                    sheet.Cell(index + 2, 5).Value = row.Kind;
                    sheet.Cell(index + 2, 6).Value = row.Note ?? row.WorkNote ?? "";
                }
            });
            fileName = $"cgt-proof-{query.TaxYear}.xlsx";
        }

        return new CgtProofReport(query.TaxYear, year.Start, year.End, items.Sum(item => item.Amount), items.Length, items, standalone, fileName, workbook);
    }

    private static decimal Cost(decimal amount) => -amount;

    private static CgtSlipRef ToRef(SlipReferenceRow slip) => new(slip.SlipId, slip.FileName, slip.Link, slip.ExternalPath);
}
