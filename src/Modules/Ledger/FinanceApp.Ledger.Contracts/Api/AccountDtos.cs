namespace FinanceApp.Ledger.Contracts.Api;

public sealed record AddAccountRequest(
    string DisplayName,
    string Institution,
    string Type,
    string MaskedNumber,
    decimal? OpeningBalance = null,
    DateOnly? OpeningDate = null);

public sealed record AddAccountResponse(Guid AccountId);

public sealed record AccountListItemDto(
    Guid AccountId,
    string DisplayName,
    string Institution,
    string Type,
    string MaskedNumber,
    decimal? OpeningBalance,
    DateOnly? OpeningDate,
    Guid OwnerId,
    decimal? CurrentBalance = null,
    DateOnly? CurrentAsOf = null,
    decimal? EarliestOpeningBalance = null,
    IReadOnlyList<string>? Gaps = null);

public sealed record StatementGapDto(Guid AccountId, string DisplayName, IReadOnlyList<string> Notices, decimal? EarliestOpeningBalance, decimal? CurrentBalance, DateOnly? CurrentAsOf);
