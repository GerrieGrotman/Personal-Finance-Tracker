using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Reporting.Application.Slices.ExportPreset;

namespace FinanceApp.Reporting.Adapters.Slices.ExportPreset;

[RequiresRight(Right.View)]
internal sealed class ExportPresetEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/reports/presets/{preset}");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!request.Route.TryGetValue("preset", out var preset) || preset is not ("cgt" or "tax-year"))
        {
            return EndpointResult.BadRequest(new { code = "Reporting.Preset.Unknown", message = "Preset is cgt or tax-year." });
        }

        if (!request.Query.TryGetValue("taxYear", out var raw) || !int.TryParse(raw, out var taxYear))
        {
            return EndpointResult.BadRequest(new { code = "Reporting.Preset.TaxYear", message = "A tax year is required." });
        }

        var file = await sender.Query(new ExportPresetQuery(preset, taxYear), cancellationToken);
        return EndpointResult.Ok(new { fileName = file.FileName, contentBase64 = Convert.ToBase64String(file.Content) });
    }
}
