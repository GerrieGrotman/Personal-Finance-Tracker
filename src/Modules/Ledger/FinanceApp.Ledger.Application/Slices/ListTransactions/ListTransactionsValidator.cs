using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.ListTransactions;

internal sealed class ListTransactionsValidator : AbstractValidator<ListTransactionsQuery>
{
    public ListTransactionsValidator() => RuleFor(x => x.Text).MaximumLength(200);
}
