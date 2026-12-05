using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Reporting.Application.Slices.GetInterestByAccountMonth;

[RequiresRight(Right.View)]
internal sealed record GetInterestByAccountMonthQuery(
    DateOnly From,
    DateOnly To,
    Guid? OwnerId,
    Guid? AccountId,
    string? Month,
    bool Expanded,
    bool IncludeFees,
    bool Export) : IQuery<InterestReport>;

internal sealed record InterestReport(
    decimal Net,
    decimal MonthlyAverage,
    string Headline,
    IReadOnlyList<string> AccountNames,
    IReadOnlyList<Guid> AccountIds,
    IReadOnlyList<InterestMonth> Rows,
    IReadOnlyList<string> Insights,
    IReadOnlyList<InterestDetail> Details,
    string? WorkbookBase64);

internal sealed record InterestMonth(string Month, IReadOnlyList<InterestCell> Cells, string Total);

internal sealed record InterestCell(string Text, decimal? Amount, decimal? Charged, decimal? Rebate, decimal? Received, decimal? Fees);

internal sealed record InterestDetail(DateOnly Date, string Description, decimal Amount, string Kind);
