using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.ListStatements;

internal sealed class ListStatementsValidator : AbstractValidator<ListStatementsQuery>
{
    public ListStatementsValidator()
    {
    }
}
