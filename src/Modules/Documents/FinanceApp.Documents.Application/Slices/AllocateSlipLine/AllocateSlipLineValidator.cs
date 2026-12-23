using FluentValidation;

namespace FinanceApp.Documents.Application.Slices.AllocateSlipLine;

internal sealed class AllocateSlipLineValidator : AbstractValidator<AllocateSlipLineCommand>
{
    public AllocateSlipLineValidator()
    {
        RuleFor(x => x.SlipId).NotEmpty();
        RuleFor(x => x.LineId).NotEmpty();
        RuleFor(x => x.ChartId).NotEmpty();
    }
}
