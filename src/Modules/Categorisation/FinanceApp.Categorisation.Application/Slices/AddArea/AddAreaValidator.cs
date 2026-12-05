using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.AddArea;

internal sealed class AddAreaValidator : AbstractValidator<AddAreaCommand>
{
    public AddAreaValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
}
