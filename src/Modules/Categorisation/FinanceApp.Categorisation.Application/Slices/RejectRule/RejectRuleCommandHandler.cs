using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Slices.RejectRule;

internal sealed class RejectRuleCommandHandler(ICatalogue catalogue) : ICommandHandler<RejectRuleCommand, RejectRuleResult>
{
    public async Task<Result<RejectRuleResult>> Handle(RejectRuleCommand command, CancellationToken cancellationToken)
    {
        var rule = await catalogue.GetRuleAsync(new RuleId(command.RuleId), cancellationToken);
        if (rule is null)
        {
            return CatalogueErrors.NotPending;
        }

        var rejected = rule.Reject();
        if (rejected.IsFailure)
        {
            return rejected.Error;
        }

        await catalogue.SaveRuleAsync(rule, cancellationToken);
        await catalogue.CommitAsync(cancellationToken);
        return new RejectRuleResult(rule.Id.Value);
    }
}
