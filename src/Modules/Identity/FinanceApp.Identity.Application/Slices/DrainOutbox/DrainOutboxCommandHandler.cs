using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Slices.DrainOutbox;

internal sealed class DrainOutboxCommandHandler(IAllowList allowList, ICurrentUser user, IEnumerable<IModuleOutbox> modules)
    : ICommandHandler<DrainOutboxCommand, DrainOutboxResult>
{
    public async Task<Result<DrainOutboxResult>> Handle(DrainOutboxCommand command, CancellationToken cancellationToken)
    {
        var entry = await allowList.FindByIdAsync(user.Id.Value, cancellationToken);
        if (entry is null || !entry.IsActive || entry.Role != "Owner")
        {
            return AccessErrors.NotOwner;
        }

        var drained = 0;
        foreach (var module in modules)
        {
            drained += await module.DrainAsync(cancellationToken);
        }

        return new DrainOutboxResult(drained);
    }
}
