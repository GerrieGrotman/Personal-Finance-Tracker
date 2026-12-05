using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Ledger.Domain.Accounts;

internal static class AccountErrors
{
    public static readonly Error DisplayNameRequired =
        new("Ledger.Account.DisplayNameRequired", "An account needs a display name.");

    public static readonly Error DisplayNameTooLong =
        new("Ledger.Account.DisplayNameTooLong", "A display name is at most 80 characters.");

    public static readonly Error NumberNotMasked =
        new("Ledger.Account.NumberNotMasked", "Store a masked number (last four digits or a mask), never a full number.");

    public static readonly Error OwnerRequired =
        new("Ledger.Account.OwnerRequired", "An account needs an owner.");

    public static readonly Error OpeningDateRequired =
        new("Ledger.Account.OpeningDateRequired", "An account needs an opening date.");

    public static readonly Error UnknownType =
        new("Ledger.Account.UnknownType", "Account type must be cheque, credit card, savings, home loan, vehicle finance, investment or RA, or cash.");

    public static readonly Error InstitutionRequired =
        new("Ledger.Account.InstitutionRequired", "An account needs an institution.");
}
