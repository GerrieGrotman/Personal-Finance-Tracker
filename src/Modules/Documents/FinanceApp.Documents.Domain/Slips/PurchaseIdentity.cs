namespace FinanceApp.Documents.Domain.Slips;

internal static class PurchaseIdentity
{
    public const int StatementWindowDays = 14;

    public static string Key(string supplier, DateOnly capturedOn, decimal total, string? cardLast4)
    {
        var merchant = new string((supplier ?? "").Trim().ToUpperInvariant().Where(ch => char.IsLetterOrDigit(ch) || ch == ' ').ToArray());
        var last4 = Last4(cardLast4) ?? "";
        return $"{merchant}|{capturedOn:yyyy-MM-dd}|{Math.Abs(total):0.00}|{last4}";
    }

    public static bool SamePurchase(
        string leftSupplier,
        DateOnly leftDate,
        decimal leftTotal,
        string? leftLast4,
        string rightSupplier,
        DateOnly rightDate,
        decimal rightTotal,
        string? rightLast4)
    {
        if (Math.Abs(leftTotal) != Math.Abs(rightTotal))
        {
            return false;
        }

        if (Math.Abs(leftDate.DayNumber - rightDate.DayNumber) > 3)
        {
            return false;
        }

        if (!MerchantMatches(leftSupplier, rightSupplier))
        {
            return false;
        }

        var left = Last4(leftLast4);
        var right = Last4(rightLast4);
        return left is null || right is null || left == right;
    }

    public static bool MerchantMatches(string left, string right)
    {
        if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
        {
            return false;
        }

        return left.Contains(right.Trim(), StringComparison.OrdinalIgnoreCase)
            || right.Contains(left.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    public static string? Last4(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits = new string(value.Where(char.IsDigit).ToArray());
        return digits.Length >= 4 ? digits[^4..] : null;
    }
}
