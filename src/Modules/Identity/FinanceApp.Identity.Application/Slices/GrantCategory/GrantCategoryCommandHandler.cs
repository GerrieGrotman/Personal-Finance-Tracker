using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Slices.GrantCategory;

internal sealed class GrantCategoryCommandHandler(IAllowList allowList) : ICommandHandler<GrantCategoryCommand, GrantCategoryResult>
{
    public async Task<Result<GrantCategoryResult>> Handle(GrantCategoryCommand command, CancellationToken cancellationToken)
    {
        var entry = await allowList.FindBySubjectAsync(command.Subject, cancellationToken);
        if (entry is null)
        {
            return AccessErrors.NotAllowed;
        }

        entry.Grant(command.CategoryId);
        await allowList.SaveAsync(entry, cancellationToken);
        await allowList.CommitAsync(cancellationToken);
        return new GrantCategoryResult(entry.Subject, command.CategoryId);
    }
}
