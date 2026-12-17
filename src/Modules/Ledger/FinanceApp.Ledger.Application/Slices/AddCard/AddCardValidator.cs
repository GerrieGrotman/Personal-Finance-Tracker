using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.AddCard;

internal sealed class AddCardValidator : AbstractValidator<AddCardCommand>
{
    public AddCardValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.Last4).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Label).NotEmpty().MaximumLength(40);
    }
}
