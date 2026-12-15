using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Identity.Application.Slices.SignIn;

internal sealed record SignInCommand(string Token) : ICommand<SignInResult>;

internal sealed record SignInResult(Guid UserId, string Subject, string Role, IReadOnlyList<Guid> CategoryIds);
