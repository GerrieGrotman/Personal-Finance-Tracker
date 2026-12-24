using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Documents.Application.Slices.ImportSlipReference;

[RequiresRight(Right.Upload)]
internal sealed record ImportSlipItem(
    DateOnly? Date,
    string Supplier,
    decimal Amount,
    string? Bucket,
    string? CardLast4,
    string? FileName,
    string? Link,
    string? ExternalPath,
    string? Notes,
    Guid? TransactionId);

[RequiresRight(Right.Upload)]
internal sealed record ImportSlipReferenceCommand(IReadOnlyList<ImportSlipItem> Slips) : ICommand<ImportSlipReferenceResult>;

internal sealed record ImportSlipReferenceResult(int ImportedCount, int SkippedCount);
