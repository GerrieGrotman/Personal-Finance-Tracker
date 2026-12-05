using FluentValidation;

namespace FinanceApp.ModuleToken.Application.Slices.SliceToken;

internal sealed class SliceTokenValidator : AbstractValidator<SliceTokenCommand>
{
    public SliceTokenValidator()
    {
        RuleFor(x => x.Example).NotEmpty().MaximumLength(80);
    }
}
