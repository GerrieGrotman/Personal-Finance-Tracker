using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.ModuleToken.Application.Slices.SliceToken;

internal sealed class SliceTokenCommandHandler : ICommandHandler<SliceTokenCommand, SliceTokenResult>
{
    public Task<Result<SliceTokenResult>> Handle(SliceTokenCommand command, CancellationToken cancellationToken)
        => throw new NotImplementedException("SliceToken is a scaffold. Load the aggregate, change it, and save it.");
}
