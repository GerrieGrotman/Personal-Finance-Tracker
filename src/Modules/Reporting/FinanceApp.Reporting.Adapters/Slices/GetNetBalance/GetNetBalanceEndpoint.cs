using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Reporting.Application.Slices.GetNetBalance;

namespace FinanceApp.Reporting.Adapters.Slices.GetNetBalance;

[RequiresRight(Right.View)]
internal sealed class GetNetBalanceEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/reports/net-balance");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var from = ParseDate(request, "from") ?? new DateOnly(DateTime.UtcNow.Year, 3, 1);
        var to = ParseDate(request, "to") ?? from.AddMonths(11);
        var export = request.Query.TryGetValue("export", out var flag) && string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);
        Guid? owner = request.Query.TryGetValue("ownerId", out var raw) && Guid.TryParse(raw, out var id) ? id : null;
        return EndpointResult.Ok(await sender.Query(new GetNetBalanceQuery(from, to, owner, export), cancellationToken));
    }

    private static DateOnly? ParseDate(EndpointRequest request, string key) =>
        request.Query.TryGetValue(key, out var raw) && DateOnly.TryParse(raw, out var date) ? date : null;
}
