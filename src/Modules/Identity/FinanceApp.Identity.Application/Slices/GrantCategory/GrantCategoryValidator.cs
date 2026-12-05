using FluentValidation;

namespace FinanceApp.Identity.Application.Slices.GrantCategory;

internal sealed class GrantCategoryValidator : AbstractValidator<GrantCategoryCommand>
{
    public GrantCategoryValidator()
    {
        RuleFor(x => x.Subject).NotEmpty();
        RuleFor(x => x.CategoryId).NotEmpty();
    }
}
