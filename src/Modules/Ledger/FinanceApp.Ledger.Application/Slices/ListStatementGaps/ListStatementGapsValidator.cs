using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.ListStatementGaps;

internal sealed class ListStatementGapsValidator : AbstractValidator<ListStatementGapsQuery>
{
    public ListStatementGapsValidator()
    {
    }
}
