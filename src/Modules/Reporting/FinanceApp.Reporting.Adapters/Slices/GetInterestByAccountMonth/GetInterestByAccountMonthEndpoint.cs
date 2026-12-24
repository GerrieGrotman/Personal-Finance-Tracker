using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Reporting.Application.Slices.GetInterestByAccountMonth;

namespace FinanceApp.Reporting.Adapters.Slices.GetInterestByAccountMonth;

[RequiresRight(Right.View)]
internal sealed class GetInterestByAccountMonthEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/reports/interest");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var from = ParseDate(request, "from") ?? new DateOnly(DateTime.UtcNow.Year, 3, 1);
        var to = ParseDate(request, "to") ?? from.AddYears(1).AddDays(-1);
        try
        {
            var report = await sender.Query(new GetInterestByAccountMonthQuery(
                from,
                to,
                ParseGuid(request, "ownerId"),
                ParseGuid(request, "accountId"),
                request.Query.TryGetValue("month", out var month) ? month : null,
                Flag(request, "expanded"),
                Flag(request, "includeFees"),
                Flag(request, "export")), cancellationToken);
            return EndpointResult.Ok(report);
        }
        catch (UnauthorizedAccessException ex)
        {
            return EndpointResult.Forbidden(new { code = "GetInterestByAccountMonth.Forbidden", message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return EndpointResult.BadRequest(new { code = "GetInterestByAccountMonth.Invalid", message = ex.Message });
        }
    }

    private static bool Flag(EndpointRequest request, string key) =>
        request.Query.TryGetValue(key, out var value) && string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private static DateOnly? ParseDate(EndpointRequest request, string key) =>
        request.Query.TryGetValue(key, out var raw) && DateOnly.TryParse(raw, out var date) ? date : null;

    private static Guid? ParseGuid(EndpointRequest request, string key) =>
        request.Query.TryGetValue(key, out var raw) && Guid.TryParse(raw, out var id) ? id : null;
}
