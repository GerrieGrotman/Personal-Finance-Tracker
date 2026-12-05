using FluentValidation;

namespace FinanceApp.Categorisation.Application.Slices.ListCategories;

internal sealed class ListCategoriesValidator : AbstractValidator<ListCategoriesQuery>
{
    public ListCategoriesValidator()
    {
    }
}
