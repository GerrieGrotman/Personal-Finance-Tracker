using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Ledger.Application.Slices.AddCard;

[RequiresRight(Right.ManageAccounts)]
internal sealed record AddCardCommand(Guid AccountId, string Last4, string Label) : ICommand<AddCardResult>;

internal sealed record AddCardResult(Guid CardId);
