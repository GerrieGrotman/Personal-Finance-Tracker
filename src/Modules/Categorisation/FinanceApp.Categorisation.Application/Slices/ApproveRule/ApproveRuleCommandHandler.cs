using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Contracts.Events;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Slices.ApproveRule;

internal sealed class ApproveRuleCommandHandler(ICatalogue catalogue, ICatalogueOutbox outbox, IIdGenerator ids, IClock clock, ICorrelationId correlation) : ICommandHandler<ApproveRuleCommand, ApproveRuleResult>
{
    public async Task<Result<ApproveRuleResult>> Handle(ApproveRuleCommand command, CancellationToken cancellationToken)
    {
        var rule = await catalogue.GetRuleAsync(new RuleId(command.RuleId), cancellationToken);
        if (rule is null)
        {
            return CatalogueErrors.NotPending;
        }

        var approved = rule.ApproveAsNewVersion(new RuleId(ids.NewGuid()));
        if (approved.IsFailure)
        {
            return approved.Error;
        }

        await catalogue.SaveRuleAsync(rule, cancellationToken);
        await catalogue.AddRuleAsync(approved.Value, cancellationToken);
        await outbox.EnqueueAsync(new RuleApprovedEvent(ids.NewGuid(), clock.UtcNow, correlation.Current, approved.Value.Id.Value, approved.Value.CategoryId.Value, approved.Value.Version), cancellationToken);
        await catalogue.CommitAsync(cancellationToken);
        return new ApproveRuleResult(approved.Value.Id.Value);
    }
}
