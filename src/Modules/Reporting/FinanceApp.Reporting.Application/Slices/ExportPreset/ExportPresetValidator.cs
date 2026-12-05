using FluentValidation;

namespace FinanceApp.Reporting.Application.Slices.ExportPreset;

internal sealed class ExportPresetValidator : AbstractValidator<ExportPresetQuery>
{
    public ExportPresetValidator()
    {
        RuleFor(query => query.Preset).Must(preset => preset is "cgt" or "tax-year");
        RuleFor(query => query.TaxYear).InclusiveBetween(1900, 2200);
    }
}
