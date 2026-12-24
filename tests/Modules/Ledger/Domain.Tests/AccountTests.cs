using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Domain.Accounts;

namespace FinanceApp.Ledger.Domain.Tests;

public class AccountTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 8, 0, 0, TimeSpan.Zero);
    private static readonly UserId Owner = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    [Fact]
    public void Opening_an_account_records_the_display_name_and_owner()
    {
        var opened = Account.Open(
            new AccountId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
            "  Owner cheque  ",
            "Example Bank",
            AccountType.Cheque,
            "****1001",
            Money.Of(2000m),
            new DateOnly(2026, 3, 1),
            Owner,
            Now);

        Assert.True(opened.IsSuccess);
        Assert.Equal("Owner cheque", opened.Value.DisplayName);
        Assert.Equal(Owner, opened.Value.OwnerId);
        Assert.Equal(2000.00m, opened.Value.OpeningBalance!.Value.Amount);
        Assert.Single(opened.Value.DomainEvents);
    }

    [Fact]
    public void Opening_an_account_requires_a_display_name()
    {
        var opened = Open(displayName: "   ");

        Assert.True(opened.IsFailure);
        Assert.Equal(AccountErrors.DisplayNameRequired, opened.Error);
    }

    [Fact]
    public void Opening_an_account_with_a_full_number_keeps_it_for_encryption_and_shows_only_the_mask()
    {
        var opened = Open(maskedNumber: "1234567890123456");

        Assert.True(opened.IsSuccess);
        Assert.Equal("****3456", opened.Value.MaskedNumber);
        Assert.Equal("3456", opened.Value.Last4);
        Assert.Equal("1234567890123456", opened.Value.FullNumber);
    }

    [Fact]
    public void Opening_an_account_rejects_a_number_with_letters()
    {
        var opened = Open(maskedNumber: "12AB5678");

        Assert.True(opened.IsFailure);
        Assert.Equal(AccountErrors.NumberNotMasked, opened.Error);
    }

    [Fact]
    public void Opening_an_account_allows_a_blank_opening_balance_and_date()
    {
        var opened = Account.Open(
            new AccountId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
            "Owner cheque",
            "Example Bank",
            AccountType.Cheque,
            "****1001",
            null,
            null,
            Owner,
            Now);

        Assert.True(opened.IsSuccess);
        Assert.Null(opened.Value.OpeningBalance);
        Assert.Null(opened.Value.OpeningDate);
    }

    [Fact]
    public void Opening_an_account_requires_an_owner()
    {
        var opened = Open(owner: UserId.Empty);

        Assert.True(opened.IsFailure);
        Assert.Equal(AccountErrors.OwnerRequired, opened.Error);
    }

    private static Result<Account> Open(
        string displayName = "Owner cheque",
        string maskedNumber = "****1001",
        UserId? owner = null) =>
        Account.Open(
            new AccountId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
            displayName,
            "Example Bank",
            AccountType.Cheque,
            maskedNumber,
            Money.Of(2000m),
            new DateOnly(2026, 3, 1),
            owner ?? Owner,
            Now);
}
