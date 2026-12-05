using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Ledger.Domain.Accounts;

internal sealed record AccountOpenedDomainEvent(
    AccountId AccountId,
    UserId OwnerId,
    string DisplayName,
    DateTimeOffset OccurredUtc) : IDomainEvent;
