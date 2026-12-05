using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.AddCategory;

internal sealed class AddCategoryValidator : AbstractValidator<AddCategoryCommand>
{
    public AddCategoryValidator() => RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
}
