using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Reporting.Application.Slices.GetCgtProof;

[RequiresRight(Right.View)]
internal sealed record GetCgtProofQuery(int TaxYear, bool IncludeWorkbookBase64) : IQuery<CgtProofReport>;

internal sealed record CgtSlipRef(Guid SlipId, string? FileName, string? Link, string? ExternalPath);

internal sealed record CgtProofItem(DateOnly Date, string Supplier, decimal Amount, string Category, string? WorkNote, IReadOnlyList<CgtSlipRef> Slips);

internal sealed record CgtProofReport(
    int TaxYear,
    DateOnly From,
    DateOnly To,
    decimal Total,
    int ItemCount,
    IReadOnlyList<CgtProofItem> Items,
    IReadOnlyList<CgtSlipRef> StandaloneSlips,
    string? FileName,
    string? WorkbookBase64);
