using FluentValidation;

namespace FinanceApp.Documents.Application.Slices.StoreSlipPdf;

internal sealed class StoreSlipPdfValidator : AbstractValidator<StoreSlipPdfCommand>
{
    public StoreSlipPdfValidator()
    {
        RuleFor(x => x.SlipId).NotEmpty();
        RuleFor(x => x.FileId).NotEmpty().MaximumLength(200);
    }
}
