namespace FinanceApp.Ledger.Domain.Accounts;

internal static class AccountNumberMask
{
    public static bool IsAcceptable(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var digits = value.Count(char.IsDigit);
        if (digits == 0)
        {
            return false;
        }

        // Masked forms, or a full number (digits, spaces, dashes), which is stored encrypted.
        return digits <= 4 || value.Contains('*') || NumberForms.IsFull(value);
    }
}
