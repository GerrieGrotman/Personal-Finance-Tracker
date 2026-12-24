using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Domain.Slips;

namespace FinanceApp.Documents.Application.Slices.AttachSlipPages;

internal sealed class AttachSlipPagesCommandHandler(ISlipStore slips, ICurrentUser user, IIdGenerator ids)
    : ICommandHandler<AttachSlipPagesCommand, AttachSlipPagesResult>
{
    public async Task<Result<AttachSlipPagesResult>> Handle(AttachSlipPagesCommand command, CancellationToken cancellationToken)
    {
        var slip = await slips.GetAsync(command.SlipId, cancellationToken);
        if (slip is null || slip.OwnerId != user.Id.Value)
        {
            return SlipErrors.FileRequired;
        }

        var incoming = command.Pages.Select(page => (ids.NewGuid(), page.PageNumber, page.Role, page.FileHash)).ToArray();
        var fresh = incoming.Where(page => !slip.AlreadyHasPage(page.FileHash, page.Role)).ToArray();
        if (fresh.Length == 0)
        {
            return new AttachSlipPagesResult(slip.Id.Value, slip.Pages.Count, true);
        }

        slip.AddPages(fresh, command.FileId);

        await slips.SaveAsync(slip, cancellationToken);
        await slips.CommitAsync(cancellationToken);
        return new AttachSlipPagesResult(slip.Id.Value, slip.Pages.Count, false);
    }
}
