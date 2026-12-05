using FinanceApp.BuildingBlocks.Application;
using FinanceApp.ModuleToken.Application.Slices.SliceToken;

namespace FinanceApp.ModuleToken.Adapters.Slices.SliceToken;

internal sealed class SliceTokenQueryHandler : IScopedQueryHandler<SliceTokenQuery, IReadOnlyList<SliceTokenItem>>
{
    public Task<IReadOnlyList<SliceTokenItem>> Handle(SliceTokenQuery query, AccessScope scope, CancellationToken cancellationToken)
        => throw new NotImplementedException("Project rows and call scope.ApplyTo. Do not load an aggregate.");
}
