using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.RemoveCard;
using FinanceApp.Ledger.Domain.Cards;

namespace FinanceApp.Ledger.Application.Tests.Slices.RemoveCard;

public class RemoveCardTests
{
    [Fact]
    public async Task Removing_a_card_marks_it_inactive()
    {
        var owner = new UserId(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var card = Card.Add(new CardId(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")), new AccountId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")), owner, "1001", "Owner card").Value;
        var cards = new FakeCards(card);
        var handler = new RemoveCardCommandHandler(cards, new FakeUnitOfWork(), new MutableUser(owner));

        var result = await handler.Handle(new RemoveCardCommand(card.Id.Value), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(card.IsActive);
    }

    private sealed class FakeCards(Card card) : ICardRepository
    {
        public Task AddAsync(Card added, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<Card?> GetAsync(CardId id, CancellationToken cancellationToken) => Task.FromResult<Card?>(card);
        public Task SaveAsync(Card saved, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class MutableUser(UserId id) : ICurrentUser
    {
        public UserId Id { get; } = id;
        public bool IsAppOwner => false;
    }
}
