namespace FinanceApp.Documents.Domain.Slips;

internal sealed record SlipMatchRow(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    decimal Amount,
    string? CardLast4);

internal sealed record SlipMatchCandidate(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    decimal Amount,
    string? CardLast4,
    int Score);

internal static class SlipMatch
{
    public const int DateWindowDays = 14;

    public static IReadOnlyList<SlipMatchCandidate> Suggest(
        decimal total,
        DateOnly capturedOn,
        string supplier,
        string? cardLast4,
        IEnumerable<SlipMatchRow> rows)
    {
        var wanted = Math.Abs(total);
        var slipCard = Digits(cardLast4);
        var found = new List<SlipMatchCandidate>();
        foreach (var row in rows)
        {
            if (Math.Abs(row.Amount) != wanted)
            {
                continue;
            }

            var gap = Math.Abs(row.Date.DayNumber - capturedOn.DayNumber);
            if (gap > DateWindowDays)
            {
                continue;
            }

            var rowCard = Digits(row.CardLast4);
            if (slipCard is not null && rowCard is not null && slipCard != rowCard)
            {
                continue;
            }

            var score = 4;
            score += gap == 0 ? 3 : gap == 1 ? 2 : 1;
            if (MerchantMatches(supplier, row.Description))
            {
                score += 2;
            }

            if (slipCard is not null && rowCard == slipCard)
            {
                score += 2;
            }

            found.Add(new SlipMatchCandidate(row.TransactionId, row.Date, row.Description, row.Amount, row.CardLast4, score));
        }

        return found.OrderByDescending(item => item.Score).ThenBy(item => item.Date).ToArray();
    }

    public static bool Ambiguous(IReadOnlyList<SlipMatchCandidate> candidates) => candidates.Count != 1;

    private static bool MerchantMatches(string supplier, string description)
    {
        if (string.IsNullOrWhiteSpace(supplier) || string.IsNullOrWhiteSpace(description))
        {
            return false;
        }

        return description.Contains(supplier.Trim(), StringComparison.OrdinalIgnoreCase)
            || supplier.Contains(description.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static string? Digits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits = new string(value.Where(char.IsDigit).ToArray());
        return digits.Length >= 4 ? digits[^4..] : null;
    }
}
