using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.MarkMixedSupplier;

internal sealed class MarkMixedSupplierValidator : AbstractValidator<MarkMixedSupplierCommand>
{
    public MarkMixedSupplierValidator() => RuleFor(x => x.Token).NotEmpty().MaximumLength(80);
}
