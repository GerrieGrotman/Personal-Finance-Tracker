namespace FinanceApp.Ledger.Contracts.Api;

public sealed record AddAccountRequest(
    string DisplayName,
    string Institution,
    string Type,
    string MaskedNumber,
    decimal OpeningBalance,
    DateOnly OpeningDate);

public sealed record AddAccountResponse(Guid AccountId);

public sealed record AccountListItemDto(
    Guid AccountId,
    string DisplayName,
    string Institution,
    string Type,
    string MaskedNumber,
    decimal OpeningBalance,
    DateOnly OpeningDate,
    Guid OwnerId);
