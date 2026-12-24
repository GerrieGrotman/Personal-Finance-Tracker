using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Reporting.Application.Slices.GetNetBalance;

[RequiresRight(Right.View)]
internal sealed record GetNetBalanceQuery(DateOnly From, DateOnly To, Guid? OwnerId, bool Export) : IQuery<NetBalanceReport>;

internal sealed record NetBalanceReport(
    decimal Household,
    IReadOnlyList<OwnerTotal> Owners,
    IReadOnlyList<AccountTotal> Accounts,
    IReadOnlyList<MonthTotal> Trend,
    string? WorkbookBase64);

internal sealed record OwnerTotal(Guid OwnerId, decimal Balance);

internal sealed record AccountTotal(string Name, Guid OwnerId, decimal? Balance, DateOnly? AsOf);

internal sealed record MonthTotal(string Month, decimal? Balance);
