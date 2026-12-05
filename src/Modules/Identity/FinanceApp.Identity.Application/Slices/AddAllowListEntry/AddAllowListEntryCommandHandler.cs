using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Slices.AddAllowListEntry;

internal sealed class AddAllowListEntryCommandHandler(IAllowList allowList, IIdGenerator ids)
    : ICommandHandler<AddAllowListEntryCommand, AddAllowListEntryResult>
{
    public async Task<Result<AddAllowListEntryResult>> Handle(AddAllowListEntryCommand command, CancellationToken cancellationToken)
    {
        var entry = AllowListEntry.Add(new EntryId(ids.NewGuid()), command.Subject, command.Role);
        if (entry.IsFailure)
        {
            return entry.Error;
        }

        await allowList.AddAsync(entry.Value, cancellationToken);
        await allowList.CommitAsync(cancellationToken);
        return new AddAllowListEntryResult(entry.Value.Id.Value);
    }
}
