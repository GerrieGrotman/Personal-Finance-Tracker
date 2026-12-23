using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.SplitTransaction;

internal sealed class SplitTransactionValidator : AbstractValidator<SplitTransactionCommand>
{
    public SplitTransactionValidator()
    {
        RuleFor(x => x.TransactionId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
    }
}
