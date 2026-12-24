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
            slip.RuleFor(x => x.FileName).MaximumLength(200).When(x => x.FileName is not null);
            slip.RuleFor(x => x.Link).MaximumLength(2000).When(x => x.Link is not null);
            slip.RuleFor(x => x.ExternalPath).MaximumLength(2000).When(x => x.ExternalPath is not null);
            slip.RuleFor(x => x.Notes).MaximumLength(2000).When(x => x.Notes is not null);
            slip.RuleFor(x => x.CardLast4).MaximumLength(16).When(x => x.CardLast4 is not null);
            slip.RuleFor(x => x.Bucket).MaximumLength(40).When(x => x.Bucket is not null);
        });
    }
}
