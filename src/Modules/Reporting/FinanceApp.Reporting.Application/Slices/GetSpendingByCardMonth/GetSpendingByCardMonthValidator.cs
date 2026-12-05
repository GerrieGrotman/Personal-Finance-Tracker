using FluentValidation;

namespace FinanceApp.Reporting.Application.Slices.GetSpendingByCardMonth;

internal sealed class GetSpendingByCardMonthValidator : AbstractValidator<GetSpendingByCardMonthQuery>
{
    public GetSpendingByCardMonthValidator() => RuleFor(query => query.To).GreaterThanOrEqualTo(query => query.From);
}
