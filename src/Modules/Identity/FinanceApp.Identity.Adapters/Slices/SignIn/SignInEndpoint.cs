using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Identity.Application.Slices.SignIn;

namespace FinanceApp.Identity.Adapters.Slices.SignIn;

internal sealed class SignInEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/sign-in");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Identity.SignIn.Invalid", message = "A JSON body is required." });
        }

        var result = await sender.Send(new SignInCommand(body?.Token ?? ""), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { userId = result.Value.UserId, subject = result.Value.Subject, role = result.Value.Role, categoryIds = result.Value.CategoryIds })
            : EndpointResult.Unauthorized(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record Body(string Token);
}
