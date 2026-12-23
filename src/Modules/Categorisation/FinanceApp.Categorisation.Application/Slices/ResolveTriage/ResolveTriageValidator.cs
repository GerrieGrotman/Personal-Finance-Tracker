using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.ResolveTriage;

internal sealed class ResolveTriageValidator : AbstractValidator<ResolveTriageCommand>
{
    public ResolveTriageValidator()
    {
        RuleFor(x => x.TransactionId).NotEmpty();
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.Token).NotEmpty().MaximumLength(80);
    }
}
