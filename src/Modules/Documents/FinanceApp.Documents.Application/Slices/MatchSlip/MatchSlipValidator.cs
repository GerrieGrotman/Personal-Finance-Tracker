using FluentValidation;

namespace FinanceApp.Documents.Application.Slices.MatchSlip;

internal sealed class MatchSlipValidator : AbstractValidator<MatchSlipCommand>
{
    public MatchSlipValidator()
    {
        RuleFor(x => x.SlipId).NotEmpty();
        RuleFor(x => x.TransactionId).NotEmpty();
    }
}
