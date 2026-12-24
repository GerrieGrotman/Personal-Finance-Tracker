using FluentValidation;

namespace FinanceApp.Reporting.Application.Slices.GetCgtProof;

internal sealed class GetCgtProofValidator : AbstractValidator<GetCgtProofQuery>
{
    public GetCgtProofValidator() => RuleFor(query => query.TaxYear).InclusiveBetween(1900, 2200);
}
