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
            return latest is null
                ? new AccountTotal(row.DisplayName, row.OwnerId, row.OpeningBalance, row.Opened)
                : new AccountTotal(row.DisplayName, row.OwnerId, latest.Balance, latest.Date);
        }).ToArray();
        var owners = accounts.GroupBy(account => account.OwnerId).Select(group => new OwnerTotal(group.Key, group.Sum(account => account.Balance))).ToArray();
        var months = ReportMonths.Between(query.From, query.To);
        var trend = months.Select(month => new MonthTotal(month, rows.Sum(row => BalanceAt(row, month)))).ToArray();
        string? workbook = query.Export
            ? WorkbookFile.Base64("Net balance", sheet =>
            {
                sheet.Cell(1, 1).Value = "Account";
                sheet.Cell(1, 2).Value = "Balance";
                sheet.Cell(1, 3).Value = "As of";
                for (var index = 0; index < accounts.Length; index++)
                {
                    sheet.Cell(index + 2, 1).Value = accounts[index].Name;
                    sheet.Cell(index + 2, 2).Value = accounts[index].Balance;
                    sheet.Cell(index + 2, 3).Value = accounts[index].AsOf.ToString("yyyy-MM-dd");
                }
            })
            : null;
        return new NetBalanceReport(accounts.Sum(account => account.Balance), owners, accounts, trend, workbook);
    }

    private static decimal BalanceAt(AccountBalanceRow account, string month)
    {
        var end = DateOnly.Parse(month + "-01").AddMonths(1).AddDays(-1);
        if (account.Opened > end)
        {
            return 0;
        }

        var snapshot = account.Snapshots.Where(item => item.Date <= end).OrderByDescending(item => item.Date).FirstOrDefault();
        return snapshot?.Balance ?? account.OpeningBalance;
    }
}
