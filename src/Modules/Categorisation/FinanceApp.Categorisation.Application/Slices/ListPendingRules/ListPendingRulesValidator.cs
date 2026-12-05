using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.ListPendingRules;

internal sealed class ListPendingRulesValidator : AbstractValidator<ListPendingRulesQuery>
{
    public ListPendingRulesValidator()
    {
    }
}
