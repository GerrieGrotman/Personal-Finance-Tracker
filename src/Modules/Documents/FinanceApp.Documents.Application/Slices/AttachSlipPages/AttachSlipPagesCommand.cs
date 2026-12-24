using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Documents.Application.Slices.AttachSlipPages;

internal sealed record AttachSlipPage(int PageNumber, string Role, string? FileHash);

[RequiresRight(Right.Upload)]
internal sealed record AttachSlipPagesCommand(Guid SlipId, string FileId, IReadOnlyList<AttachSlipPage> Pages) : ICommand<AttachSlipPagesResult>;

internal sealed record AttachSlipPagesResult(Guid SlipId, int Pages, bool Duplicate);
