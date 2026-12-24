using FluentValidation;

namespace FinanceApp.Documents.Application.Slices.AttachSlipPages;

internal sealed class AttachSlipPagesValidator : AbstractValidator<AttachSlipPagesCommand>
{
    public AttachSlipPagesValidator()
    {
        RuleFor(x => x.SlipId).NotEmpty();
        RuleFor(x => x.FileId).NotEmpty().MaximumLength(200);
    }
}
