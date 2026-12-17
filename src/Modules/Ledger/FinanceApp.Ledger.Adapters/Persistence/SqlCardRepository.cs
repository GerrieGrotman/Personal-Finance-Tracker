using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Domain.Cards;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Persistence;

internal sealed class SqlCardRepository(LedgerDbContext db, INumberProtector protector) : ICardRepository
{
    public Task AddAsync(Card card, CancellationToken cancellationToken)
    {
        db.Cards.Add(Map(card));
        return Task.CompletedTask;
    }

    public async Task<Card?> GetAsync(CardId id, CancellationToken cancellationToken)
    {
        var row = await db.Cards.FirstOrDefaultAsync(card => card.Id == id.Value, cancellationToken);
        return row is null ? null : Card.Restore(new CardId(row.Id), new AccountId(row.AccountId), new UserId(row.OwnerId), row.Last4, row.Label, row.IsActive);
    }

    public async Task SaveAsync(Card card, CancellationToken cancellationToken)
    {
        var row = await db.Cards.FirstAsync(item => item.Id == card.Id.Value, cancellationToken);
        row.IsActive = card.IsActive;
        row.Label = card.Label;
    }

    public async Task<IReadOnlyList<Card>> ListActiveForAccountAsync(AccountId accountId, CancellationToken cancellationToken)
    {
        var rows = await db.Cards.AsNoTracking().Where(card => card.AccountId == accountId.Value && card.IsActive).ToListAsync(cancellationToken);
        return rows.Select(row => Card.Restore(new CardId(row.Id), new AccountId(row.AccountId), new UserId(row.OwnerId), row.Last4, row.Label, row.IsActive)).ToArray();
    }

    private CardRow Map(Card card) => new()
    {
        Id = card.Id.Value,
        AccountId = card.AccountId.Value,
        OwnerId = card.OwnerId.Value,
        Last4 = card.Last4,
        EncryptedNumber = card.FullNumber is null ? null : protector.Protect(card.FullNumber),
        Label = card.Label,
        IsActive = card.IsActive
    };
}
