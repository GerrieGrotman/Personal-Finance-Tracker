using FluentValidation;

namespace FinanceApp.ModuleToken.Application.Slices.SliceToken;

internal sealed class SliceTokenValidator : AbstractValidator<SliceTokenQuery>
{
    public SliceTokenValidator()
    {
        RuleFor(x => x.Filter).MaximumLength(80).When(x => x.Filter is not null);
    }
}
