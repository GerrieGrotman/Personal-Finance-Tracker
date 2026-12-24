using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.SplitTransaction;

internal sealed class SplitTransactionValidator : AbstractValidator<SplitTransactionCommand>
{
    public SplitTransactionValidator()
    {
        RuleFor(x => x.TransactionId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleFor(x => x.WorkNote).MaximumLength(200);
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(item => item.Note).MaximumLength(200);
            line.RuleFor(item => item.Percentage).InclusiveBetween(0, 100).When(item => item.Percentage is not null);
        });
    }
}
