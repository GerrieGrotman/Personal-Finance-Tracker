using FluentValidation;

namespace FinanceApp.Documents.Application.Slices.ImportSlipReference;

internal sealed class ImportSlipReferenceValidator : AbstractValidator<ImportSlipReferenceCommand>
{
    public ImportSlipReferenceValidator()
    {
        RuleFor(x => x.Slips).NotNull();
        RuleForEach(x => x.Slips).ChildRules(slip =>
        {
            slip.RuleFor(x => x.Supplier).NotEmpty().MaximumLength(80);
        });
    }
}
