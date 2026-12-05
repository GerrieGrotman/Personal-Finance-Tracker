using FluentValidation;

namespace FinanceApp.Reporting.Application.Slices.GetNetBalance;

internal sealed class GetNetBalanceValidator : AbstractValidator<GetNetBalanceQuery>
{
    public GetNetBalanceValidator() => RuleFor(query => query.To).GreaterThanOrEqualTo(query => query.From);
}
