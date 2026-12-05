using FinanceApp.Ledger.Domain.Cards;

namespace FinanceApp.Ledger.Domain.Transactions;

internal enum CardChannel
{
    Unknown = 0,
    Card = 1,
    Cash = 2,
    Eft = 3
}

internal enum TransactionKind
{
    Other = 0,
    InterestCharged = 1,
    InterestRebate = 2,
    InterestReceived = 3,
    Fee = 4,
    Transfer = 5,
    Tax = 6,
    EmployeeRa = 7
}

internal enum SnapshotSource
{
    Statement = 0,
    Manual = 1
}

internal static class CardAttribution
{
    public static (CardChannel Channel, Guid? CardId, string? Last4) Resolve(string? channel, string? last4, IEnumerable<Card> cards)
    {
        var hint = channel?.Trim().ToLowerInvariant();
        if (hint is "cash")
        {
            return (CardChannel.Cash, null, null);
        }

        if (hint is "eft" or "debit" or "debit-order")
        {
            return (CardChannel.Eft, null, null);
        }

        var digits = new string((last4 ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length == 4)
        {
            var match = cards.FirstOrDefault(card => card.IsActive && card.Last4 == digits);
            if (match is not null)
            {
                return (CardChannel.Card, match.Id.Value, digits);
            }
        }

        return (CardChannel.Unknown, null, null);
    }
}

internal static class TransactionKinds
{
    public static TransactionKind Parse(string? kind) => kind?.Trim().ToLowerInvariant().Replace(' ', '-') switch
    {
        "interest-charged" or "interest" => TransactionKind.InterestCharged,
        "interest-rebate" or "rebate" => TransactionKind.InterestRebate,
        "interest-received" => TransactionKind.InterestReceived,
        "fee" or "fees" => TransactionKind.Fee,
        "transfer" or "settlement" => TransactionKind.Transfer,
        "tax" => TransactionKind.Tax,
        "employee-ra" or "ra" => TransactionKind.EmployeeRa,
        _ => TransactionKind.Other
    };
}
