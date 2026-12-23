using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;
using FinanceApp.Ledger.Contracts;

namespace FinanceApp.Categorisation.Application.Slices.ResolveTriage;

internal sealed class ResolveTriageCommandHandler(ICatalogue catalogue, IAllocationWriter allocations, IIdGenerator ids)
    : ICommandHandler<ResolveTriageCommand, ResolveTriageResult>
{
    public async Task<Result<ResolveTriageResult>> Handle(ResolveTriageCommand command, CancellationToken cancellationToken)
    {
        var level = string.Equals(command.Level, "item", StringComparison.OrdinalIgnoreCase) ? RuleLevel.Item : RuleLevel.Supplier;
        var rule = MappingRule.Propose(new RuleId(ids.NewGuid()), command.Token, new CategoryId(command.AccountId), 10, RuleSource.Learned, level);
        if (rule.IsFailure)
        {
            return rule.Error;
        }

        await allocations.AssignAsync(command.TransactionId, command.AccountId, cancellationToken);
        await catalogue.ClassifyAsync(command.TransactionId, command.AccountId, cancellationToken);
        await catalogue.RememberChoiceAsync(ids.NewGuid(), command.Token, command.AccountId, command.TransactionId, cancellationToken);
        await catalogue.AddRuleAsync(rule.Value, cancellationToken);
        await catalogue.CommitAsync(cancellationToken);
        return new ResolveTriageResult(command.TransactionId, rule.Value.Id.Value);
    }
}
