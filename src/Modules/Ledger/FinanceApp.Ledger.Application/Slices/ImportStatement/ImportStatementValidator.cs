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
        RuleFor(x => x.FileName).MaximumLength(200).When(x => x.FileName is not null);
        RuleFor(x => x.ContentType).MaximumLength(100).When(x => x.ContentType is not null);
        RuleFor(x => x.ContentBase64).NotEmpty().When(x => !string.IsNullOrWhiteSpace(x.FileName) && x.ExistingFile is null);
        RuleFor(x => x.FileName).NotEmpty().When(x => !string.IsNullOrWhiteSpace(x.ContentBase64));
        RuleFor(x => x.ExistingFile!.FileId).NotEmpty().When(x => x.ExistingFile is not null);
        RuleFor(x => x.ExistingFile!.Sha256).MaximumLength(64).When(x => x.ExistingFile is not null && !string.IsNullOrWhiteSpace(x.ExistingFile.Sha256));
    }
}
