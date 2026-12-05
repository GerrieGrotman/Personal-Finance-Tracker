using FluentValidation;

namespace FinanceApp.Identity.Application.Slices.DrainOutbox;

internal sealed class DrainOutboxValidator : AbstractValidator<DrainOutboxCommand>
{
    public DrainOutboxValidator()
    {
    }
}
