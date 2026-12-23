using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Documents.Application.Slices.StoreSlipPdf;

internal sealed record StoreSlipPdfPage(int PageNumber, string Role);

[RequiresRight(Right.Upload)]
internal sealed record StoreSlipPdfCommand(Guid SlipId, string FileId, IReadOnlyList<StoreSlipPdfPage> Pages) : ICommand<StoreSlipPdfResult>;

internal sealed record StoreSlipPdfResult(Guid SlipId, string FileId);
