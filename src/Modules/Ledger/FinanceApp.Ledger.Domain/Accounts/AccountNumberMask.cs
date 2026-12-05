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

        return digits <= 4 || value.Contains('*');
    }
}
