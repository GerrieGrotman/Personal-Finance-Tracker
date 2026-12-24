using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Ledger.Application.Slices.DownloadStatement;

[RequiresRight(Right.View)]
internal sealed record DownloadStatementQuery(Guid StatementId) : IQuery<DownloadStatementResult?>;

internal sealed record DownloadStatementResult(string Outcome, byte[]? Content, string? FileName, string? ContentType);
