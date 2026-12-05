using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.ImportStatement;

internal sealed class ImportStatementValidator : AbstractValidator<ImportStatementCommand>
{
    public ImportStatementValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.Transactions).NotNull();
        RuleForEach(x => x.Transactions).ChildRules(row =>
        {
            row.RuleFor(x => x.Description).NotEmpty().MaximumLength(200);
            row.RuleFor(x => x.Date).Must(date => date != default);
        });
    }
}
