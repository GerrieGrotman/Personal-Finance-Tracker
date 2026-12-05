using FluentValidation;

namespace FinanceApp.Reporting.Application.Slices.GetInterestByAccountMonth;

internal sealed class GetInterestByAccountMonthValidator : AbstractValidator<GetInterestByAccountMonthQuery>
{
    public GetInterestByAccountMonthValidator() => RuleFor(query => query.To).GreaterThanOrEqualTo(query => query.From);
}
