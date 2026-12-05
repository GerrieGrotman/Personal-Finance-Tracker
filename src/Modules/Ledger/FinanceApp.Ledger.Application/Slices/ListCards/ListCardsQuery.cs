using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Application.Slices.ListCards;

[RequiresRight(Right.View)]
internal sealed record ListCardsQuery(Guid? AccountId) : IQuery<IReadOnlyList<CardListItemDto>>;
