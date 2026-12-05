using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.DryRunRule;

namespace FinanceApp.Categorisation.Adapters.Slices.DryRunRule;

[RequiresRight(Right.View)]
internal sealed class DryRunRuleEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/rules/{ruleId}/dry-run");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!request.Route.TryGetValue("ruleId", out var raw) || !Guid.TryParse(raw, out var ruleId))
        {
            return EndpointResult.BadRequest(new { code = "Categorisation.Rule.Invalid", message = "A rule id is required." });
        }

        var from = ParseDate(request, "from") ?? new DateOnly(2000, 1, 1);
        var to = ParseDate(request, "to") ?? new DateOnly(2100, 1, 1);
        var result = await sender.Query(new DryRunRuleQuery(ruleId, from, to), cancellationToken);
        return EndpointResult.Ok(result);
    }

    private static DateOnly? ParseDate(EndpointRequest request, string key) =>
        request.Query.TryGetValue(key, out var raw) && DateOnly.TryParse(raw, out var date) ? date : null;
}
