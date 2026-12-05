using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.ProposeRule;

namespace FinanceApp.Categorisation.Adapters.Slices.ProposeRule;

[RequiresRight(Right.EditCategory)]
internal sealed class ProposeRuleEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/rules");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Deserialize<RuleBody>(request.Body ?? "", new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (body is null)
        {
            return EndpointResult.BadRequest(new { code = "Categorisation.Rule.Invalid", message = "A body is required." });
        }

        var result = await sender.Send(new ProposeRuleCommand(body.Token, body.CategoryId, body.Priority, body.Source ?? "learned"), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Created(new { ruleId = result.Value.RuleId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record RuleBody(string Token, Guid CategoryId, int Priority, string? Source);
}
