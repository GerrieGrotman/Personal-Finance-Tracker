using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.ListAccounts;

internal sealed class ListAccountsValidator : AbstractValidator<ListAccountsQuery>
{
    public ListAccountsValidator()
    {
        RuleFor(x => x.DisplayNameContains)
            .MaximumLength(80)
            .When(x => x.DisplayNameContains is not null);
    }
}
