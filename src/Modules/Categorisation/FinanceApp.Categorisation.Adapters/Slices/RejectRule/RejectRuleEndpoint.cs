using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.RejectRule;

namespace FinanceApp.Categorisation.Adapters.Slices.RejectRule;

[RequiresRight(Right.EditCategory)]
internal sealed class RejectRuleEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/rules/{ruleId}/reject");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!request.Route.TryGetValue("ruleId", out var raw) || !Guid.TryParse(raw, out var ruleId))
        {
            return EndpointResult.BadRequest(new { code = "Categorisation.Rule.Invalid", message = "A rule id is required." });
        }

        var result = await sender.Send(new RejectRuleCommand(ruleId), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { ruleId = result.Value.RuleId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }
}
