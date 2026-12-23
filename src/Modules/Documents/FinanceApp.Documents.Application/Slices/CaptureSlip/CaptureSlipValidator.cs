using FluentValidation;

namespace FinanceApp.Documents.Application.Slices.CaptureSlip;

internal sealed class CaptureSlipValidator : AbstractValidator<CaptureSlipCommand>
{
    public CaptureSlipValidator()
    {
        RuleFor(x => x.FileId).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Supplier).MaximumLength(80);
    }
}
