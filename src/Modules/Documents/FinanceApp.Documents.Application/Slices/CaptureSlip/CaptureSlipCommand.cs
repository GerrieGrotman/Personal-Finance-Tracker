using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Documents.Application.Slices.CaptureSlip;

[RequiresRight(Right.Upload)]
internal sealed record CaptureSlipLine(string Text, decimal Amount);

internal sealed record CaptureSlipPage(int PageNumber, string Role);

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
    string? CardLast4 = null,
    IReadOnlyList<CaptureSlipPage>? Pages = null,
    decimal? PaymentAmount = null,
    string? PaymentLast4 = null,
    string? FileHash = null) : ICommand<CaptureSlipResult>;

internal sealed record CaptureSlipResult(Guid SlipId, int Lines, bool Duplicate);
