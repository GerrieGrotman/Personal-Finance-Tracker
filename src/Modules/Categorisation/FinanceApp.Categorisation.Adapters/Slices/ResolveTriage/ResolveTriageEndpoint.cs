using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.ResolveTriage;

namespace FinanceApp.Categorisation.Adapters.Slices.ResolveTriage;

[RequiresRight(Right.EditCategory)]
internal sealed class ResolveTriageEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/triage");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Categorisation.Triage.Invalid", message = "A JSON body is required." });
        }

        var result = await sender.Send(new ResolveTriageCommand(body.TransactionId, body.AccountId, body.Token, body.Level ?? "supplier"), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { transactionId = result.Value.TransactionId, ruleId = result.Value.RuleId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record Body(Guid TransactionId, Guid AccountId, string Token, string? Level);
}
