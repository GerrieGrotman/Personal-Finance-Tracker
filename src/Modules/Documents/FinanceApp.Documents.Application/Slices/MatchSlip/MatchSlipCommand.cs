using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Documents.Application.Slices.MatchSlip;

[RequiresRight(Right.ManageAccounts)]
internal sealed record MatchSlipCommand(Guid SlipId, Guid TransactionId) : ICommand<MatchSlipResult>;

internal sealed record MatchSlipResult(Guid SlipId, Guid TransactionId);
