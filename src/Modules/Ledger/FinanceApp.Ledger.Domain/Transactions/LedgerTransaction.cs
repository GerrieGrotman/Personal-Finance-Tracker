using System.Security.Cryptography;
using System.Text;
using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Ledger.Domain.Transactions;

internal readonly record struct TransactionId(Guid Value);

internal static class TransactionErrors
{
    public static readonly Error AccountRequired = new("Ledger.Transaction.AccountRequired", "A transaction needs an account.");
    public static readonly Error DescriptionRequired = new("Ledger.Transaction.DescriptionRequired", "A transaction needs a description.");
    public static readonly Error NotOwned = new("Ledger.Transaction.NotOwned", "You can only import into an account you own.");
}

internal static class TransactionFingerprint
{
    public static string Of(AccountId accountId, DateOnly date, decimal amount, string description, decimal balance)
    {
        var raw = string.Join('|', accountId.Value.ToString("N"), date.ToString("yyyy-MM-dd"), amount.ToString("0.00"), description.Trim(), balance.ToString("0.00"));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    }
}

internal sealed class LedgerTransaction : AggregateRoot<TransactionId>
{
    private LedgerTransaction(
        TransactionId id,
        AccountId accountId,
        UserId ownerId,
        TransactionMoment moment,
        string description,
        Money amount,
        Money balance,
        string fingerprint)
        : base(id)
    {
        AccountId = accountId;
        OwnerId = ownerId;
        Moment = moment;
        Description = description;
        Amount = amount;
        Balance = balance;
        Fingerprint = fingerprint;
    }

    public AccountId AccountId { get; }

    public UserId OwnerId { get; }

    public TransactionMoment Moment { get; }

    public string Description { get; }

    public Money Amount { get; }

    public Money Balance { get; }

    public string Fingerprint { get; }

    public Guid? CategoryId { get; private set; }

    public CardChannel Channel { get; private set; }

    public Guid? CardId { get; private set; }

    public string? CardLast4 { get; private set; }

    public TransactionKind Kind { get; private set; }

    public bool StaffPayment { get; private set; }

    public string? WorkNote { get; private set; }

    public Result<bool> DescribeWork(bool staffPayment, string? workNote)
    {
        if (workNote is { Length: > 200 })
        {
            return AllocationSplit.NoteTooLong;
        }

        StaffPayment = staffPayment;
        WorkNote = string.IsNullOrWhiteSpace(workNote) ? null : workNote.Trim();
        return true;
    }

    public void AssignCategory(Guid categoryId)
    {
        if (categoryId == Guid.Empty || CategoryId is not null)
        {
            return;
        }

        CategoryId = categoryId;
    }

    public void Place(Guid categoryId)
    {
        if (categoryId != Guid.Empty)
        {
            CategoryId = categoryId;
        }
    }

    public void Attribute(CardChannel channel, Guid? cardId, string? cardLast4, TransactionKind kind)
    {
        Channel = channel;
        CardId = cardId;
        CardLast4 = cardLast4;
        Kind = kind;
    }

    public static Result<LedgerTransaction> Record(
        TransactionId id,
        AccountId accountId,
        UserId ownerId,
        DateOnly date,
        TimeOnly? time,
        TimeSource source,
        string description,
        decimal amount,
        decimal balance)
    {
        if (accountId.Value == Guid.Empty || ownerId == UserId.Empty)
        {
            return TransactionErrors.NotOwned;
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            return TransactionErrors.DescriptionRequired;
        }

        var moment = TransactionMoment.Create(date, time, source);
        var money = Money.Of(amount);
        var running = Money.Of(balance);
        var fingerprint = TransactionFingerprint.Of(accountId, date, money.Amount, description, running.Amount);
        return new LedgerTransaction(id, accountId, ownerId, moment, description.Trim(), money, running, fingerprint);
    }

    internal static LedgerTransaction Restore(
        TransactionId id,
        AccountId accountId,
        UserId ownerId,
        DateOnly date,
        TimeOnly? time,
        TimeSource source,
        string description,
        decimal amount,
        decimal balance,
        string fingerprint,
        Guid? categoryId,
        CardChannel channel = CardChannel.Unknown,
        Guid? cardId = null,
        string? cardLast4 = null,
        TransactionKind kind = TransactionKind.Other,
        bool staffPayment = false,
        string? workNote = null)
    {
        var transaction = new LedgerTransaction(
            id,
            accountId,
            ownerId,
            TransactionMoment.Create(date, time, source),
            description,
            Money.Of(amount),
            Money.Of(balance),
            fingerprint);
        transaction.CategoryId = categoryId;
        transaction.Attribute(channel, cardId, cardLast4, kind);
        transaction.StaffPayment = staffPayment;
        transaction.WorkNote = workNote;
        return transaction;
    }
}
