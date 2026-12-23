using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Documents.Application.Slices.CaptureSlip;

[RequiresRight(Right.Upload)]
internal sealed record CaptureSlipLine(string Text, decimal Amount);

[RequiresRight(Right.Upload)]
internal sealed record CaptureSlipCommand(
    string FileId,
    string Supplier,
    DateOnly? CapturedOn,
    string Kind,
    bool Cash,
    decimal Total,
    decimal Vat,
    decimal Discount,
    bool Partial,
    IReadOnlyList<CaptureSlipLine> Lines,
    string? CardLast4 = null) : ICommand<CaptureSlipResult>;

internal sealed record CaptureSlipResult(Guid SlipId, int Lines);
