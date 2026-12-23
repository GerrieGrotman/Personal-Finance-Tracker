using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.ResolveTriage;

[RequiresRight(Right.EditCategory)]
internal sealed record ResolveTriageCommand(Guid TransactionId, Guid AccountId, string Token, string Level) : ICommand<ResolveTriageResult>;

internal sealed record ResolveTriageResult(Guid TransactionId, Guid? RuleId);
