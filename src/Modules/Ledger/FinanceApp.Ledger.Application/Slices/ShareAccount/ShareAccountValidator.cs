using FluentValidation;

namespace FinanceApp.Ledger.Application.Slices.ShareAccount;

internal sealed class ShareAccountValidator : AbstractValidator<ShareAccountCommand>
{
    public ShareAccountValidator()
    {
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.GranteeUserId).NotEmpty();
        RuleFor(x => x.Level).NotEmpty();
    }
}
