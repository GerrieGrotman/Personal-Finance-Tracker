using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.ListTriage;

[RequiresRight(Right.EditCategory)]
internal sealed record ListTriageQuery : IQuery<IReadOnlyList<TriageItem>>
{
    public static readonly ListTriageQuery Instance = new();
}

internal sealed record PastChoice(Guid AccountId, int Count);

internal sealed record TriageItem(
    Guid TransactionId,
    DateOnly Date,
    string Description,
    decimal Amount,
    string Reason,
    IReadOnlyList<PastChoice> PastChoices,
    Guid? SlipId = null,
    Guid? LineId = null,
    decimal AllocatedPercent = 0,
    decimal RemainingPercent = 100,
    bool StaffPayment = false,
    string? WorkNote = null);
