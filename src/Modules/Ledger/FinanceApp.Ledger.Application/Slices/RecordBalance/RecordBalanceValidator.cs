using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.RecordBalance;

internal sealed class RecordBalanceValidator : AbstractValidator<RecordBalanceCommand>
{
    public RecordBalanceValidator() => RuleFor(command => command.AccountId).NotEmpty();
}
