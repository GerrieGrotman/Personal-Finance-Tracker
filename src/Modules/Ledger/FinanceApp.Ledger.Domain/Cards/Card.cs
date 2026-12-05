using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Ledger.Domain.Cards;

internal readonly record struct CardId(Guid Value);

internal static class CardErrors
{
    public static readonly Error AccountRequired = new("Ledger.Card.AccountRequired", "A card must belong to an account.");
    public static readonly Error Last4Invalid = new("Ledger.Card.Last4Invalid", "A card is stored as exactly four digits.");
    public static readonly Error LabelRequired = new("Ledger.Card.LabelRequired", "A card needs a label.");
    public static readonly Error NotFound = new("Ledger.Card.NotFound", "That card does not exist.");
    public static readonly Error NotOwned = new("Ledger.Card.NotOwned", "You can only change cards on your own account.");
}

internal sealed class Card : AggregateRoot<CardId>
{
    private Card(CardId id, AccountId accountId, UserId ownerId, string last4, string label, bool isActive)
        : base(id)
    {
        AccountId = accountId;
        OwnerId = ownerId;
        Last4 = last4;
        Label = label;
        IsActive = isActive;
    }

    public AccountId AccountId { get; }

    public UserId OwnerId { get; }

    public string Last4 { get; }

    public string Label { get; }

    public bool IsActive { get; private set; }

    public string Masked => "****" + Last4;

    public static Result<Card> Add(CardId id, AccountId accountId, UserId ownerId, string last4, string label)
    {
        if (accountId.Value == Guid.Empty)
        {
            return CardErrors.AccountRequired;
        }

        if (ownerId == UserId.Empty)
        {
            return CardErrors.NotOwned;
        }

        var digits = last4?.Trim() ?? "";
        if (digits.Length != 4 || digits.Any(character => !char.IsDigit(character)))
        {
            return CardErrors.Last4Invalid;
        }

        if (string.IsNullOrWhiteSpace(label) || label.Trim().Length > 40)
        {
            return CardErrors.LabelRequired;
        }

        return new Card(id, accountId, ownerId, digits, label.Trim(), true);
    }

    public Result<bool> Remove()
    {
        IsActive = false;
        return Result<bool>.Ok(true);
    }

    internal static Card Restore(CardId id, AccountId accountId, UserId ownerId, string last4, string label, bool isActive) =>
        new(id, accountId, ownerId, last4, label, isActive);
}
