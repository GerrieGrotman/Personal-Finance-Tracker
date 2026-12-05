using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Application.Slices.ListCards;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Slices.ListCards;

internal sealed class ListCardsQueryHandler(LedgerDbContext db)
    : IScopedQueryHandler<ListCardsQuery, IReadOnlyList<CardListItemDto>>
{
    public async Task<IReadOnlyList<CardListItemDto>> Handle(ListCardsQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var cards = db.Cards.AsNoTracking().Where(row => row.IsActive);
        var visible = scope.ApplyTo(cards, accountColumn: row => row.AccountId, ownerColumn: row => row.OwnerId);
        if (query.AccountId is { } accountId)
        {
            visible = visible.Where(row => row.AccountId == accountId);
        }

        return await visible.OrderBy(row => row.Label)
            .Select(row => new CardListItemDto(row.Id, row.AccountId, "****" + row.Last4, row.Label, row.OwnerId))
            .ToListAsync(cancellationToken);
    }
}
