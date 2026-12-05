using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Ledger.Application.Slices.ImportStatement;

[RequiresRight(Right.Upload)]
internal sealed record ImportStatementCommand(
    Guid AccountId,
    IReadOnlyList<ImportRow> Transactions) : ICommand<ImportStatementResult>;

internal sealed record ImportRow(
    DateOnly Date,
    TimeOnly? Time,
    string? TimeSource,
    string Description,
    decimal Amount,
    decimal Balance);

internal sealed record ImportStatementResult(int Added, int AlreadyThere);
