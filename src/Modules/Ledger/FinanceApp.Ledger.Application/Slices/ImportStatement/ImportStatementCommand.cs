using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Ledger.Application.Slices.ImportStatement;

[RequiresRight(Right.Upload)]
internal sealed record ImportStatementCommand(
    Guid AccountId,
    IReadOnlyList<ImportRow> Transactions,
    DateOnly? ClosingDate = null,
    decimal? ClosingBalance = null,
    int? StatementNumber = null,
    decimal? OpeningBalance = null,
    string? FileName = null,
    string? ContentType = null,
    string? ContentBase64 = null) : ICommand<ImportStatementResult>;

internal sealed record ImportRow(
    DateOnly Date,
    TimeOnly? Time,
    string? TimeSource,
    string Description,
    decimal Amount,
    decimal Balance,
    string? CardLast4 = null,
    string? Channel = null,
    string? Kind = null);

internal sealed record ImportStatementResult(int Added, int AlreadyThere);
