using FluentValidation;

namespace FinanceApp.Reporting.Application.Slices.ExportTransactions;

internal sealed class ExportTransactionsValidator : AbstractValidator<ExportTransactionsQuery>
{
    public ExportTransactionsValidator() => RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From);
}
