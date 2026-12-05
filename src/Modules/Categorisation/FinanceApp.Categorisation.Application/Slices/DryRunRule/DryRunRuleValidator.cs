using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.DryRunRule;

internal sealed class DryRunRuleValidator : AbstractValidator<DryRunRuleQuery>
{
    public DryRunRuleValidator()
    {
        RuleFor(query => query.RuleId).NotEmpty();
        RuleFor(query => query.To).GreaterThanOrEqualTo(query => query.From);
    }
}
