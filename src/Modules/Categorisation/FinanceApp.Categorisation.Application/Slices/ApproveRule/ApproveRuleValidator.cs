using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.ApproveRule;

internal sealed class ApproveRuleValidator : AbstractValidator<ApproveRuleCommand>
{
    public ApproveRuleValidator() => RuleFor(x => x.RuleId).NotEmpty();
}
