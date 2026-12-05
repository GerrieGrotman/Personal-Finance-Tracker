using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Slices.ApproveRule;

internal sealed class ApproveRuleCommandHandler(ICatalogue catalogue) : ICommandHandler<ApproveRuleCommand, ApproveRuleResult>
{
    public async Task<Result<ApproveRuleResult>> Handle(ApproveRuleCommand command, CancellationToken cancellationToken)
    {
        var rule = await catalogue.GetRuleAsync(new RuleId(command.RuleId), cancellationToken);
        if (rule is null)
        {
            return CatalogueErrors.NotPending;
        }

        var approved = rule.Approve();
        if (approved.IsFailure)
        {
            return approved.Error;
        }

        await catalogue.SaveRuleAsync(rule, cancellationToken);
        await catalogue.CommitAsync(cancellationToken);
        return new ApproveRuleResult(rule.Id.Value);
    }
}
