using FluentValidation;

namespace FinanceApp.Identity.Application.Slices.AddAllowListEntry;

internal sealed class AddAllowListEntryValidator : AbstractValidator<AddAllowListEntryCommand>
{
    public AddAllowListEntryValidator()
    {
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Role).NotEmpty();
    }
}
