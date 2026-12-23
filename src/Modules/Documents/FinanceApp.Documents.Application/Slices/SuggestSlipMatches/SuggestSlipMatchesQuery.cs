using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Documents.Application.Slices.SuggestSlipMatches;

[RequiresRight(Right.View)]
internal sealed record SuggestSlipMatchesQuery(Guid SlipId) : IQuery<SuggestSlipMatchesResult>;

internal sealed record SuggestSlipMatchesItem(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    decimal Amount,
    string? CardLast4,
    int Score);

internal sealed record SuggestSlipMatchesResult(bool Ambiguous, bool AutoConfirmed, IReadOnlyList<SuggestSlipMatchesItem> Candidates);
