using ClosedXML.Excel;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Reporting.Application.Slices.GetSpendingByCardMonth;

namespace FinanceApp.Reporting.Adapters.Slices.GetSpendingByCardMonth;

internal sealed class GetSpendingByCardMonthQueryHandler(ILedgerQueries ledger, ICategorisationQueries categories, IDocumentsQueries slips)
    : IScopedQueryHandler<GetSpendingByCardMonthQuery, SpendingReport>
{
    public async Task<SpendingReport> Handle(GetSpendingByCardMonthQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var grants = scope.AccountGrants.ToDictionary(pair => pair.Key, pair => (int)pair.Value);
        var catalogue = await categories.ListAsync(cancellationToken);
        var farm = catalogue.Where(item => item.Farm || item.Bucket == "farm").Select(item => item.CategoryId).ToHashSet();
        var excluded = catalogue.Where(item => !item.CountsInSpending || item.Bucket is "tax" or "employee-ra" or "capital-gain").Select(item => item.CategoryId).ToHashSet();
        var rows = await ledger.ReportSpendingRowsAsync(scope.UserId.Value, grants, query.From, query.To, (int)AccountAccessLevel.Totals, cancellationToken);
        var visible = scope.ApplyCategories(
            scope.ApplyTo(rows.AsQueryable(), row => row.AccountId, row => row.OwnerId, AccountAccessLevel.Totals),
            row => row.CategoryId).ToList();
        if (query.OwnerId is Guid ownerId)
        {
            visible = visible.Where(row => row.OwnerId == ownerId).ToList();
        }

        visible.AddRange(await CashRowsAsync(scope, query.From, query.To, cancellationToken));
        visible = scope.ApplyCategories(visible.AsQueryable(), row => row.CategoryId).ToList();

        var spending = visible.Where(row => IsSpending(row, farm, excluded, query.IncludeFarm)).ToList();
        var months = ReportMonths.Between(query.From, query.To);
        var lines = spending.GroupBy(Key).Select(group =>
        {
            var sample = group.First();
            var amounts = months.Select(month => group.Where(row => ReportMonths.Of(row.Date) == month).Sum(row => Math.Abs(row.Amount))).ToArray();
            return new SpendingLine(group.Key, Label(sample), sample.Channel == "Card" ? sample.AccountName : "", amounts, amounts.Sum());
        }).OrderBy(line => line.Label).ToArray();

        var details = new List<SpendingDetail>();
        if (!string.IsNullOrWhiteSpace(query.CardKey) && !string.IsNullOrWhiteSpace(query.Month))
        {
            var drilled = await ledger.ReportSpendingRowsAsync(scope.UserId.Value, grants, query.From, query.To, (int)AccountAccessLevel.Transactions, cancellationToken);
            var open = scope.ApplyCategories(
                scope.ApplyTo(drilled.AsQueryable(), row => row.AccountId, row => row.OwnerId, AccountAccessLevel.Transactions),
                row => row.CategoryId);
            details = open.Where(row => IsSpending(row, farm, excluded, query.IncludeFarm) && Key(row) == query.CardKey && ReportMonths.Of(row.Date) == query.Month)
                .Select(row => new SpendingDetail(row.Date, row.Description, row.Amount, row.AccountName))
                .ToList();
        }

        string? workbook = null;
        if (query.Export)
        {
            workbook = WorkbookFile.Base64("Spending", sheet => Write(sheet, months, lines));
        }

        return new SpendingReport(months, lines, lines.Sum(line => line.Total), details, workbook);
    }

    private async Task<IReadOnlyList<ReportTransactionRow>> CashRowsAsync(AccessScope scope, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var lines = await slips.CashLinesAsync(scope.UserId.Value, from, to, cancellationToken);
        return lines.Select(line => new ReportTransactionRow(
            line.SlipId,
            Guid.Empty,
            line.OwnerId,
            "Cash slip",
            line.Date,
            line.Date,
            line.Text,
            -Math.Abs(line.Amount),
            line.ChartId,
            "Cash",
            null,
            null,
            null,
            "Other")).ToArray();
    }

    private static bool IsSpending(ReportTransactionRow row, HashSet<Guid> farm, HashSet<Guid> excluded, bool includeFarm)
    {
        if (row.Kind != "Other" || row.Amount >= 0)
        {
            return false;
        }

        if (row.CategoryId is Guid category && excluded.Contains(category))
        {
            return false;
        }

        return includeFarm || row.CategoryId is not Guid farmId || !farm.Contains(farmId);
    }

    private static string Key(ReportTransactionRow row) => row.Channel switch
    {
        "Card" when row.CardId is Guid id => "card:" + id,
        "Cash" => "cash",
        "Eft" => "eft",
        _ => "unknown"
    };

    private static string Label(ReportTransactionRow row) => row.Channel switch
    {
        "Card" => "****" + (row.CardLast4 ?? "") + " " + (row.CardLabel ?? ""),
        "Cash" => "Cash",
        "Eft" => "EFT/debit order",
        _ => "Unknown card"
    };

    private static void Write(IXLWorksheet sheet, IReadOnlyList<string> months, IReadOnlyList<SpendingLine> lines)
    {
        sheet.Cell(1, 1).Value = "Card";
        sheet.Cell(1, 2).Value = "Account";
        for (var index = 0; index < months.Count; index++)
        {
            sheet.Cell(1, index + 3).Value = months[index];
        }

        sheet.Cell(1, months.Count + 3).Value = "Total";
        for (var row = 0; row < lines.Count; row++)
        {
            sheet.Cell(row + 2, 1).Value = lines[row].Label;
            sheet.Cell(row + 2, 2).Value = lines[row].AccountName;
            for (var column = 0; column < lines[row].Amounts.Count; column++)
            {
                sheet.Cell(row + 2, column + 3).Value = lines[row].Amounts[column];
            }

            sheet.Cell(row + 2, months.Count + 3).Value = lines[row].Total;
        }
    }
}
