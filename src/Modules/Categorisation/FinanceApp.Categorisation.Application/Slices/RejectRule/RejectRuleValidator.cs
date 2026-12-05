using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.RejectRule;

internal sealed class RejectRuleValidator : AbstractValidator<RejectRuleCommand>
{
    public RejectRuleValidator() => RuleFor(command => command.RuleId).NotEmpty();
}
