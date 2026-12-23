using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Domain.Slips;

namespace FinanceApp.Documents.Application.Slices.StoreSlipPdf;

internal sealed class StoreSlipPdfCommandHandler(ISlipStore slips, ICurrentUser user, IIdGenerator ids)
    : ICommandHandler<StoreSlipPdfCommand, StoreSlipPdfResult>
{
    public async Task<Result<StoreSlipPdfResult>> Handle(StoreSlipPdfCommand command, CancellationToken cancellationToken)
    {
        var slip = await slips.GetAsync(command.SlipId, cancellationToken);
        if (slip is null || slip.OwnerId != user.Id.Value)
        {
            return SlipErrors.FileRequired;
        }

        var pages = command.Pages.Select(page => (ids.NewGuid(), page.PageNumber, page.Role)).ToArray();
        var stored = slip.StorePdf(command.FileId, pages);
        if (stored.IsFailure)
        {
            return stored.Error;
        }

        await slips.SaveAsync(slip, cancellationToken);
        await slips.CommitAsync(cancellationToken);
        return new StoreSlipPdfResult(slip.Id.Value, slip.FileId);
    }
}
