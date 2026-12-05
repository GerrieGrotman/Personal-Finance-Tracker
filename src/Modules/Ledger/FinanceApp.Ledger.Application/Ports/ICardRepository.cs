using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Domain.Cards;

namespace FinanceApp.Ledger.Application.Ports;

internal interface ICardRepository
{
    Task AddAsync(Card card, CancellationToken cancellationToken);

    Task<Card?> GetAsync(CardId id, CancellationToken cancellationToken);

    Task SaveAsync(Card card, CancellationToken cancellationToken);

    Task<IReadOnlyList<Card>> ListActiveForAccountAsync(AccountId accountId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Card>>([]);
}
