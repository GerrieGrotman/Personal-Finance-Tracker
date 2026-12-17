using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Ledger.Domain.Accounts;

internal sealed class Account : AggregateRoot<AccountId>
{
    private Account(
        AccountId id,
        string displayName,
        string institution,
        AccountType type,
        string maskedNumber,
        Money openingBalance,
        DateOnly openingDate,
        UserId ownerId)
        : base(id)
    {
        DisplayName = displayName;
        Institution = institution;
        Type = type;
        MaskedNumber = maskedNumber;
        OpeningBalance = openingBalance;
        OpeningDate = openingDate;
        OwnerId = ownerId;
    }

    public string DisplayName { get; }

    public string Institution { get; }

    public AccountType Type { get; }

    public string MaskedNumber { get; }

    /// <summary>Last four digits, kept in plain text for matching masked statement and slip numbers.</summary>
    public string Last4 { get; private set; } = "";

    /// <summary>The full number, digits only, held in memory only until the repository encrypts it. Null when only a mask was given.</summary>
    public string? FullNumber { get; private set; }

    public Money OpeningBalance { get; }

    public DateOnly OpeningDate { get; }

    public UserId OwnerId { get; }

    public static Result<Account> Open(
        AccountId id,
        string displayName,
        string institution,
        AccountType type,
        string maskedNumber,
        Money openingBalance,
        DateOnly openingDate,
        UserId ownerId,
        DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return AccountErrors.DisplayNameRequired;
        }

        var name = displayName.Trim();
        if (name.Length > 80)
        {
            return AccountErrors.DisplayNameTooLong;
        }

        if (string.IsNullOrWhiteSpace(institution))
        {
            return AccountErrors.InstitutionRequired;
        }

        if (ownerId == UserId.Empty)
        {
            return AccountErrors.OwnerRequired;
        }

        if (openingDate == default)
        {
            return AccountErrors.OpeningDateRequired;
        }

        if (!AccountNumberMask.IsAcceptable(maskedNumber))
        {
            return AccountErrors.NumberNotMasked;
        }

        var given = maskedNumber.Trim();
        var allDigits = NumberForms.Digits(given);
        var full = NumberForms.IsFull(given);
        var account = new Account(
            id,
            name,
            institution.Trim(),
            type,
            full ? NumberForms.Mask(NumberForms.Last4(allDigits)) : given,
            openingBalance,
            openingDate,
            ownerId);
        account.Last4 = NumberForms.Last4(allDigits);
        account.FullNumber = full ? allDigits : null;
        account.Raise(new AccountOpenedDomainEvent(id, ownerId, name, now));
        return account;
    }

    internal static Account Restore(
        AccountId id,
        string displayName,
        string institution,
        AccountType type,
        string maskedNumber,
        Money openingBalance,
        DateOnly openingDate,
        UserId ownerId) =>
        new(id, displayName, institution, type, maskedNumber, openingBalance, openingDate, ownerId);
}
