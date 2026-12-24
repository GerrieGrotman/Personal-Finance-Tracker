using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Reporting.Application.Slices.GetSpendingByCardMonth;

namespace FinanceApp.Reporting.Adapters.Slices.GetSpendingByCardMonth;

[RequiresRight(Right.View)]
internal sealed class GetSpendingByCardMonthEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/reports/spending");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var from = ParseDate(request, "from") ?? new DateOnly(DateTime.UtcNow.Year, 3, 1);
        var to = ParseDate(request, "to") ?? from.AddYears(1).AddDays(-1);
        var includeFarm = !request.Query.TryGetValue("includeFarm", out var farm) || !string.Equals(farm, "false", StringComparison.OrdinalIgnoreCase);
        Guid? owner = ParseGuid(request, "ownerId");
        request.Query.TryGetValue("cardKey", out var cardKey);
        request.Query.TryGetValue("month", out var month);
        var export = request.Query.TryGetValue("export", out var flag) && string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);
        try
        {
            var report = await sender.Query(new GetSpendingByCardMonthQuery(from, to, includeFarm, owner, cardKey, month, export), cancellationToken);
            return EndpointResult.Ok(report);
        }
        catch (UnauthorizedAccessException ex)
        {
            return EndpointResult.Forbidden(new { code = "GetSpendingByCardMonth.Forbidden", message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return EndpointResult.BadRequest(new { code = "GetSpendingByCardMonth.Invalid", message = ex.Message });
        }
    }

    private static DateOnly? ParseDate(EndpointRequest request, string key) =>
        request.Query.TryGetValue(key, out var raw) && DateOnly.TryParse(raw, out var date) ? date : null;

    private static Guid? ParseGuid(EndpointRequest request, string key) =>
        request.Query.TryGetValue(key, out var raw) && Guid.TryParse(raw, out var id) ? id : null;
}
