using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Reporting.Application.Slices.GetNetBalance;

namespace FinanceApp.Reporting.Adapters.Slices.GetNetBalance;

internal sealed class GetNetBalanceQueryHandler(ILedgerQueries ledger)
    : IScopedQueryHandler<GetNetBalanceQuery, NetBalanceReport>
{
    public async Task<NetBalanceReport> Handle(GetNetBalanceQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var grants = scope.AccountGrants.ToDictionary(pair => pair.Key, pair => (int)pair.Value);
        var rows = (await ledger.AccountBalancesAsync(scope.UserId.Value, grants, cancellationToken)).ToList();
        rows = scope.ApplyTo(rows.AsQueryable(), row => row.AccountId, row => row.OwnerId, AccountAccessLevel.Totals).ToList();
        if (query.OwnerId is Guid ownerId)
        {
            rows = rows.Where(row => row.OwnerId == ownerId).ToList();
        }

        var accounts = rows.Select(row =>
        {
            var latest = row.Snapshots.OrderByDescending(snapshot => snapshot.Date).FirstOrDefault();
            if (latest is not null)
            {
                return new AccountTotal(row.DisplayName, row.OwnerId, latest.Balance, latest.Date);
            }

            return row.OpeningBalance is decimal opening
                ? new AccountTotal(row.DisplayName, row.OwnerId, opening, row.Opened)
                : new AccountTotal(row.DisplayName, row.OwnerId, null, null);
        }).ToArray();
        var known = accounts.Where(account => account.Balance is not null).ToArray();
        var owners = known.GroupBy(account => account.OwnerId).Select(group => new OwnerTotal(group.Key, group.Sum(account => account.Balance!.Value))).ToArray();
        var months = ReportMonths.Between(query.From, query.To);
        var trend = months.Select(month => new MonthTotal(month, MonthBalance(rows, month))).ToArray();
        string? workbook = query.Export
            ? WorkbookFile.Base64("Net balance", sheet =>
            {
                sheet.Cell(1, 1).Value = "Account";
                sheet.Cell(1, 2).Value = "Balance";
                sheet.Cell(1, 3).Value = "As of";
                for (var index = 0; index < accounts.Length; index++)
                {
                    sheet.Cell(index + 2, 1).Value = accounts[index].Name;
                    if (accounts[index].Balance is decimal balance)
                    {
                        sheet.Cell(index + 2, 2).Value = balance;
                    }

                    sheet.Cell(index + 2, 3).Value = accounts[index].AsOf?.ToString("yyyy-MM-dd") ?? "No statements yet";
                }
            })
            : null;
        return new NetBalanceReport(known.Sum(account => account.Balance!.Value), owners, accounts, trend, workbook);
    }

    private static decimal? MonthBalance(IReadOnlyList<AccountBalanceRow> rows, string month)
    {
        var start = DateOnly.Parse(month + "-01");
        var end = start.AddMonths(1).AddDays(-1);
        decimal total = 0;
        var any = false;
        foreach (var account in rows)
        {
            var snapshot = account.Snapshots
                .Where(item => item.Date >= start && item.Date <= end)
                .OrderByDescending(item => item.Date)
                .FirstOrDefault();
            if (snapshot is null)
            {
                continue;
            }

            total += snapshot.Balance;
            any = true;
        }

        return any ? total : null;
    }
}
