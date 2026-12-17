namespace FinanceApp.Ledger.Domain.Accounts;

/// <summary>
/// Helpers for full account and card numbers and the masked forms statements and slips show.
/// </summary>
internal static class NumberForms
{
    /// <summary>Digits only, spaces and dashes removed.</summary>
    public static string Digits(string? value) => new((value ?? "").Where(char.IsDigit).ToArray());

    /// <summary>True when the value is a full number: only digits, spaces or dashes, and at least 6 digits.</summary>
    public static bool IsFull(string? value)
    {
        var text = (value ?? "").Trim();
        if (text.Length == 0 || text.Any(c => !char.IsDigit(c) && c != ' ' && c != '-'))
        {
            return false;
        }

        var digits = Digits(text).Length;
        return digits is >= 6 and <= 19;
    }

    public static string Last4(string digits) => digits.Length <= 4 ? digits : digits[^4..];

    public static string Mask(string last4) => "****" + last4;
}
