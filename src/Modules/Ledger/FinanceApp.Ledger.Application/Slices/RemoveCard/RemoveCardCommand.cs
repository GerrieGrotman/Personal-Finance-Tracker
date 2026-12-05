using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Ledger.Application.Slices.RemoveCard;

[RequiresRight(Right.ManageAccounts)]
internal sealed record RemoveCardCommand(Guid CardId) : ICommand<RemoveCardResult>;

internal sealed record RemoveCardResult(Guid CardId);
