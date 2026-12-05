using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.ListCards;

internal sealed class ListCardsValidator : AbstractValidator<ListCardsQuery>
{
    public ListCardsValidator()
    {
    }
}
