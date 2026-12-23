using FluentValidation;

namespace FinanceApp.Documents.Application.Slices.CaptureSlip;

internal sealed class CaptureSlipValidator : AbstractValidator<CaptureSlipCommand>
{
    public CaptureSlipValidator()
    {
        RuleFor(x => x.FileId).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Supplier).MaximumLength(80);
        RuleFor(x => x.CardLast4).MaximumLength(16).When(x => x.CardLast4 is not null);
    }
}
