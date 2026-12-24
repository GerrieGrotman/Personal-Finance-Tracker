using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.GetTransaction;

internal sealed class GetTransactionValidator : AbstractValidator<GetTransactionQuery>
{
    public GetTransactionValidator() => RuleFor(x => x.TransactionId).NotEmpty();
}
