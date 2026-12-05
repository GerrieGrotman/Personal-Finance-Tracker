using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.ModuleToken.Application.Slices.SliceToken;

[RequiresRight(Right.View)]
internal sealed record SliceTokenQuery(string? Filter) : IQuery<IReadOnlyList<SliceTokenItem>>;

internal sealed record SliceTokenItem(Guid Id, string Label);
