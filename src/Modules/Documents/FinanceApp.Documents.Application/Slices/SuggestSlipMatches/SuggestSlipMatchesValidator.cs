using FluentValidation;

namespace FinanceApp.Documents.Application.Slices.SuggestSlipMatches;

internal sealed class SuggestSlipMatchesValidator : AbstractValidator<SuggestSlipMatchesQuery>
{
    public SuggestSlipMatchesValidator()
    {
        RuleFor(x => x.SlipId).NotEmpty();
    }
}
