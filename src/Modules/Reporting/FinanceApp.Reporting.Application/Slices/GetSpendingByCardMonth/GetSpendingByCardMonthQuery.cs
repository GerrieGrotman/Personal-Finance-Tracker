using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Reporting.Application.Slices.GetSpendingByCardMonth;

[RequiresRight(Right.View)]
internal sealed record GetSpendingByCardMonthQuery(
    DateOnly From,
    DateOnly To,
    bool IncludeFarm,
    Guid? OwnerId,
    string? CardKey,
    string? Month,
    bool Export) : IQuery<SpendingReport>;

internal sealed record SpendingReport(
    IReadOnlyList<string> Months,
    IReadOnlyList<SpendingLine> Lines,
    decimal GrandTotal,
    IReadOnlyList<SpendingDetail> Details,
    string? WorkbookBase64);

internal sealed record SpendingLine(string Key, string Label, string AccountName, IReadOnlyList<decimal> Amounts, decimal Total);

internal sealed record SpendingDetail(DateOnly Date, string Description, decimal Amount, string AccountName);
