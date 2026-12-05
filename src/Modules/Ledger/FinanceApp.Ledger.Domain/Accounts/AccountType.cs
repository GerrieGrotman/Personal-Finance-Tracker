using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Ledger.Domain.Accounts;

internal enum AccountType
{
    Cheque = 1,
    CreditCard = 2,
    Savings = 3,
    HomeLoan = 4,
    VehicleFinance = 5,
    InvestmentOrRa = 6,
    Cash = 7
}

internal static class AccountTypes
{
    public static Result<AccountType> Parse(string? text)
    {
        var key = text?
            .Trim()
            .Replace(" ", "", StringComparison.Ordinal)
            .Replace("-", "", StringComparison.Ordinal)
            .ToLowerInvariant();

        var type = key switch
        {
            "cheque" or "check" => AccountType.Cheque,
            "creditcard" => AccountType.CreditCard,
            "savings" => AccountType.Savings,
            "homeloan" => AccountType.HomeLoan,
            "vehiclefinance" => AccountType.VehicleFinance,
            "investment" or "ra" or "investmentorra" => AccountType.InvestmentOrRa,
            "cash" => AccountType.Cash,
            _ => (AccountType?)null
        };

        return type is { } parsed ? parsed : AccountErrors.UnknownType;
    }

    public static string ToDisplayName(this AccountType type) => type switch
    {
        AccountType.Cheque => "Cheque",
        AccountType.CreditCard => "Credit card",
        AccountType.Savings => "Savings",
        AccountType.HomeLoan => "Home loan",
        AccountType.VehicleFinance => "Vehicle finance",
        AccountType.InvestmentOrRa => "Investment or RA",
        AccountType.Cash => "Cash",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown account type.")
    };
}
