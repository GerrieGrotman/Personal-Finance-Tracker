using FluentValidation;

namespace FinanceApp.Identity.Application.Slices.SignIn;

internal sealed class SignInValidator : AbstractValidator<SignInCommand>
{
    public SignInValidator() => RuleFor(x => x.Token).NotEmpty();
}
