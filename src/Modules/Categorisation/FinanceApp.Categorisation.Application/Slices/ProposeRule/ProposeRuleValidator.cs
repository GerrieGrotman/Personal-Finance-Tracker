using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.ProposeRule;

internal sealed class ProposeRuleValidator : AbstractValidator<ProposeRuleCommand>
{
    public ProposeRuleValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(80);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Source).NotEmpty();
    }
}
