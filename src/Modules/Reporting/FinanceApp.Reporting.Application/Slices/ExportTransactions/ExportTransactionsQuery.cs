using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Reporting.Application.Slices.ExportTransactions;

[RequiresRight(Right.View)]
internal sealed record ExportTransactionsQuery(DateOnly From, DateOnly To, string? Text) : IQuery<ExportFile>;

internal sealed record ExportFile(byte[] Content, string FileName);
