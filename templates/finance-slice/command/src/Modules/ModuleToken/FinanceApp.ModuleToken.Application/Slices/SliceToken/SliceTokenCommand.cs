using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.ModuleToken.Application.Slices.SliceToken;

[RequiresRight(Right.EditCategory)]
internal sealed record SliceTokenCommand(string Example) : ICommand<SliceTokenResult>;

internal sealed record SliceTokenResult(Guid Id);
