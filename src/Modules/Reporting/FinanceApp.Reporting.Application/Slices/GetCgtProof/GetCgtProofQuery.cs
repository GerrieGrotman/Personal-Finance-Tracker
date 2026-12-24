using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Reporting.Application.Slices.GetCgtProof;

[RequiresRight(Right.View)]
internal sealed record GetCgtProofQuery(int TaxYear, bool IncludeWorkbookBase64) : IQuery<CgtProofReport>;

internal sealed record CgtProofItem(DateOnly Date, string Supplier, decimal Amount, string Category, string? WorkNote);

internal sealed record CgtProofReport(int TaxYear, decimal Total, int ItemCount, IReadOnlyList<CgtProofItem> Items, string? FileName, string? WorkbookBase64);
