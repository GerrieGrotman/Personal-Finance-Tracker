using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Contracts.Events;
using FinanceApp.Ledger.Domain.Accounts;

namespace FinanceApp.Ledger.Application.Slices.AddAccount;

internal static class AccountChangedEventMapper
{
    public static AccountChangedEvent From(Account account, DateTimeOffset occurredUtc, Guid correlationId, Guid eventId) =>
        new(
            eventId,
            occurredUtc,
            correlationId,
            account.Id.Value,
            account.OwnerId.Value,
            account.DisplayName);
}
