using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Slices.SignIn;

internal sealed class SignInCommandHandler(IIdTokenValidator tokens, IAllowList allowList, IFirstOwnerBootstrap bootstrap) : ICommandHandler<SignInCommand, SignInResult>
{
    public async Task<Result<SignInResult>> Handle(SignInCommand command, CancellationToken cancellationToken)
    {
        var subject = await tokens.SubjectAsync(command.Token, cancellationToken);
        if (string.IsNullOrWhiteSpace(subject))
        {
            return AccessErrors.NotAllowed;
        }

        var entry = await allowList.FindBySubjectAsync(subject, cancellationToken);
        if (entry is null)
        {
            entry = await bootstrap.TryAdmitAsync(subject, cancellationToken);
        }

        if (entry is null || !entry.IsActive)
        {
            return AccessErrors.NotAllowed;
        }

        return new SignInResult(entry.Id.Value, entry.Subject, entry.Role, entry.Categories);
    }
}
