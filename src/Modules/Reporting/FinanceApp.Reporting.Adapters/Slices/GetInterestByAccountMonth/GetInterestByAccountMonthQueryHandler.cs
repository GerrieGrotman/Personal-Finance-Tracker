using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Reporting.Application.Slices.GetInterestByAccountMonth;

namespace FinanceApp.Reporting.Adapters.Slices.GetInterestByAccountMonth;

internal sealed class GetInterestByAccountMonthQueryHandler(ILedgerQueries ledger, ICategorisationQueries categories)
    : IScopedQueryHandler<GetInterestByAccountMonthQuery, InterestReport>
{
    private static readonly string[] InterestKinds = ["InterestCharged", "InterestRebate", "InterestReceived"];

    public async Task<InterestReport> Handle(GetInterestByAccountMonthQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var grants = scope.AccountGrants.ToDictionary(pair => pair.Key, pair => (int)pair.Value);
        var interestAccounts = (await categories.ListAsync(cancellationToken))
            .Where(item => string.Equals(item.Name, "Interest", StringComparison.OrdinalIgnoreCase))
            .Select(item => item.CategoryId)
            .ToHashSet();
        var accounts = (await ledger.AccountBalancesAsync(scope.UserId.Value, grants, cancellationToken)).ToList();
        accounts = scope.ApplyTo(accounts.AsQueryable(), row => row.AccountId, row => row.OwnerId, AccountAccessLevel.Totals).ToList();
        if (query.OwnerId is Guid ownerId)
        {
            accounts = accounts.Where(account => account.OwnerId == ownerId).ToList();
        }

        var windowStart = TaxYear.Of(query.From).Start.AddYears(-1);
        var rows = await ledger.ReportSpendingRowsAsync(scope.UserId.Value, grants, windowStart, query.To, (int)AccountAccessLevel.Totals, cancellationToken);
        var visible = scope.ApplyCategories(
            scope.ApplyTo(rows.AsQueryable(), row => row.AccountId, row => row.OwnerId, AccountAccessLevel.Totals),
            row => row.CategoryId).ToList();
        if (query.OwnerId is Guid selectedOwner)
        {
            visible = visible.Where(row => row.OwnerId == selectedOwner).ToList();
        }
        var months = ReportMonths.Between(query.From, query.To);
        var table = months.Select(month =>
        {
            var cells = accounts.Select(account => Cell(account, month, visible, interestAccounts)).ToArray();
            var numbers = cells.Where(cell => cell.Amount is not null).Select(cell => cell.Amount!.Value).ToArray();
            var total = numbers.Length == 0 ? cells.All(cell => cell.Text == "n/a") ? "n/a" : "not filed" : numbers.Sum().ToString("0.00");
            return new InterestMonth(month, cells, total);
        }).ToArray();

        var numeric = table.SelectMany(month => month.Cells).Where(cell => cell.Amount is not null).Select(cell => cell.Amount!.Value).ToArray();
        var net = numeric.Sum();
        var monthsWithFigures = table.Count(month => month.Cells.Any(cell => cell.Amount is not null));
        var average = monthsWithFigures == 0 ? 0 : decimal.Round(net / monthsWithFigures, 2, MidpointRounding.AwayFromZero);
        var byAccount = accounts.Select((account, index) => (account.DisplayName, Net: table.Sum(month => month.Cells[index].Amount ?? 0))).ToArray();
        var headline = Headline(net, byAccount);
        var insights = Insights(query, visible, accounts, table, interestAccounts);
        var details = await Details(query, scope, grants, interestAccounts, cancellationToken);
        string? workbook = query.Export ? WorkbookFile.Base64("Interest", sheet => Write(sheet, accounts, table, query.Expanded)) : null;
        return new InterestReport(net, average, headline, accounts.Select(account => account.DisplayName).ToArray(), accounts.Select(account => account.AccountId).ToArray(), table, insights, details, workbook);
    }

    private static InterestCell Cell(AccountBalanceRow account, string month, IReadOnlyList<ReportTransactionRow> rows, HashSet<Guid> interestAccounts)
    {
        if (account.Opened is DateOnly opened && string.CompareOrdinal(ReportMonths.Of(opened), month) > 0)
        {
            return new InterestCell("n/a", null, null, null, null, null);
        }

        var mine = rows.Where(row => row.AccountId == account.AccountId && ReportMonths.Of(row.Date) == month).ToList();
        var interest = mine.Where(row => IsInterest(row, interestAccounts)).ToList();
        var filed = account.Snapshots.Any(snapshot => ReportMonths.Of(snapshot.Date) == month);
        if (!filed && interest.Count == 0)
        {
            return new InterestCell("not filed", null, null, null, null, null);
        }

        var charged = interest.Where(row => ChargeKind(row) == "InterestCharged").Sum(row => row.Amount);
        var rebate = interest.Where(row => ChargeKind(row) == "InterestRebate").Sum(row => row.Amount);
        var received = interest.Where(row => ChargeKind(row) == "InterestReceived").Sum(row => row.Amount);
        var fees = mine.Where(row => row.Kind == "Fee").Sum(row => row.Amount);
        return new InterestCell((charged + rebate + received).ToString("0.00"), charged + rebate + received, charged, rebate, received, fees);
    }

    private static bool IsInterest(ReportTransactionRow row, HashSet<Guid> interestAccounts) =>
        InterestKinds.Contains(row.Kind) || (row.CategoryId is Guid id && interestAccounts.Contains(id));

    private static string ChargeKind(ReportTransactionRow row)
    {
        if (InterestKinds.Contains(row.Kind))
        {
            return row.Kind;
        }

        if (row.Amount < 0)
        {
            return "InterestCharged";
        }

        return row.Description.Contains("rebate", StringComparison.OrdinalIgnoreCase) ? "InterestRebate" : "InterestReceived";
    }

    private static string Headline(decimal net, IReadOnlyList<(string Name, decimal Net)> accounts)
    {
        if (accounts.Count == 0 || net == 0)
        {
            return "No interest in this period.";
        }

        var top = accounts.OrderByDescending(account => Math.Abs(account.Net)).First();
        var share = decimal.Round(Math.Abs(top.Net) / Math.Abs(net) * 100m, 0, MidpointRounding.AwayFromZero);
        return $"Net interest {net:0.00}. {top.Name} is {share}%.";
    }

    private static List<string> Insights(GetInterestByAccountMonthQuery query, IReadOnlyList<ReportTransactionRow> rows, IReadOnlyList<AccountBalanceRow> accounts, IReadOnlyList<InterestMonth> table, HashSet<Guid> interestAccounts)
    {
        var insights = new List<string>();
        var thisYear = TaxYear.Of(query.To);
        var last = new TaxYear(thisYear.EndingYear - 1);
        decimal Year(TaxYear year) => rows.Where(row => IsInterest(row, interestAccounts) && year.Contains(row.Date)).Sum(row => row.Amount);
        insights.Add($"Tax year {thisYear.EndingYear} is {Year(thisYear):0.00} against {Year(last):0.00} in {last.EndingYear}.");
        for (var index = 0; index < accounts.Count; index++)
        {
            var best = table.Where(month => month.Cells[index].Amount is not null).OrderByDescending(month => Math.Abs(month.Cells[index].Amount!.Value)).FirstOrDefault();
            if (best is not null)
            {
                insights.Add($"{accounts[index].DisplayName} is highest in {best.Month}.");
            }
        }

        var rebateMonths = table.Where(month => month.Cells.Any(cell => (cell.Rebate ?? 0) != 0)).Select(month => month.Month).ToArray();
        if (rebateMonths.Length > 0 && rebateMonths.Length < table.Count(month => month.Cells.Any(cell => cell.Amount is not null)))
        {
            insights.Add($"Rebates stop after {rebateMonths.Last()}.");
        }

        var gaps = table.Sum(month => month.Cells.Count(cell => cell.Text == "not filed"));
        if (gaps > 0)
        {
            insights.Add($"{gaps} account-months are not filed.");
        }

        return insights;
    }

    private async Task<IReadOnlyList<InterestDetail>> Details(GetInterestByAccountMonthQuery query, AccessScope scope, Dictionary<Guid, int> grants, HashSet<Guid> interestAccounts, CancellationToken cancellationToken)
    {
        if (query.AccountId is not Guid accountId || string.IsNullOrWhiteSpace(query.Month))
        {
            return [];
        }

        var rows = await ledger.ReportSpendingRowsAsync(scope.UserId.Value, grants, query.From, query.To, (int)AccountAccessLevel.Transactions, cancellationToken);
        var visible = scope.ApplyCategories(
            scope.ApplyTo(rows.AsQueryable(), row => row.AccountId, row => row.OwnerId, AccountAccessLevel.Transactions),
            row => row.CategoryId);
        return visible.Where(row => row.AccountId == accountId && ReportMonths.Of(row.Date) == query.Month && (IsInterest(row, interestAccounts) || (query.IncludeFees && row.Kind == "Fee")))
            .Select(row => new InterestDetail(row.Date, row.Description, row.Amount, ChargeKind(row)))
            .ToArray();
    }

    private static void Write(ClosedXML.Excel.IXLWorksheet sheet, IReadOnlyList<AccountBalanceRow> accounts, IReadOnlyList<InterestMonth> table, bool expanded)
    {
        sheet.Cell(1, 1).Value = "Month";
        for (var index = 0; index < accounts.Count; index++)
        {
            sheet.Cell(1, index + 2).Value = accounts[index].DisplayName;
        }

        sheet.Cell(1, accounts.Count + 2).Value = "Total";
        for (var row = 0; row < table.Count; row++)
        {
            sheet.Cell(row + 2, 1).Value = table[row].Month;
            for (var column = 0; column < table[row].Cells.Count; column++)
            {
                var cell = table[row].Cells[column];
                sheet.Cell(row + 2, column + 2).Value = expanded
                    ? $"{cell.Text} charged {cell.Charged:0.00} rebate {cell.Rebate:0.00} received {cell.Received:0.00}"
                    : cell.Text;
            }

            sheet.Cell(row + 2, accounts.Count + 2).Value = table[row].Total;
        }
    }
}
