using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.RemoveCard;

internal sealed class RemoveCardValidator : AbstractValidator<RemoveCardCommand>
{
    public RemoveCardValidator() => RuleFor(x => x.CardId).NotEmpty();
}
