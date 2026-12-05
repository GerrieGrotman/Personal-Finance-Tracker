using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.AddAccount;

internal sealed class AddAccountValidator : AbstractValidator<AddAccountCommand>
{
    public AddAccountValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Institution).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Type).NotEmpty().MaximumLength(40);
        RuleFor(x => x.MaskedNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.OpeningDate).Must(date => date != default).WithMessage("An opening date is required.");
    }
}
