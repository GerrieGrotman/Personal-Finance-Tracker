using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Domain.Cards;
using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Domain.Tests;

public class CardAndTransactionTests
{
    private static readonly AccountId Account = new(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
    private static readonly UserId Owner = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    [Fact]
    public void Adding_a_card_stores_four_digits_and_a_mask()
    {
        var card = Card.Add(new CardId(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")), Account, Owner, "1001", "Owner card");

        Assert.True(card.IsSuccess);
        Assert.Equal("1001", card.Value.Last4);
        Assert.Equal("****1001", card.Value.Masked);
        Assert.Equal(Account, card.Value.AccountId);
    }

    [Fact]
    public void Adding_a_card_rejects_a_full_number()
    {
        var card = Card.Add(new CardId(Guid.NewGuid()), Account, Owner, "1234567890123456", "Owner card");

        Assert.Equal(CardErrors.Last4Invalid, card.Error);
    }

    [Fact]
    public void Removing_a_card_makes_it_inactive()
    {
        var card = Card.Add(new CardId(Guid.NewGuid()), Account, Owner, "1001", "Owner card").Value;

        Assert.True(card.Remove().IsSuccess);
        Assert.False(card.IsActive);
    }

    [Fact]
    public void A_fingerprint_is_stable_and_unknown_time_is_blank()
    {
        var first = LedgerTransaction.Record(
            new TransactionId(Guid.NewGuid()), Account, Owner, new DateOnly(2026, 10, 15), new TimeOnly(0, 0), TimeSource.Unknown,
            "Corner Grocer", -80m, 1920m);
        var second = LedgerTransaction.Record(
            new TransactionId(Guid.NewGuid()), Account, Owner, new DateOnly(2026, 10, 15), null, TimeSource.Statement,
            "Corner Grocer", -80m, 1920m);

        Assert.Null(first.Value.Moment.Time);
        Assert.Equal(first.Value.Fingerprint, second.Value.Fingerprint);
    }
}
