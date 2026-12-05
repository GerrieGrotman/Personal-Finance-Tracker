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

        var account = new Account(
            id,
            name,
            institution.Trim(),
            type,
            maskedNumber.Trim(),
            openingBalance,
            openingDate,
            ownerId);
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
