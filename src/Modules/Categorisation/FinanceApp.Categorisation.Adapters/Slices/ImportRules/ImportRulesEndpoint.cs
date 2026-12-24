using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.ImportRules;

namespace FinanceApp.Categorisation.Adapters.Slices.ImportRules;

[RequiresRight(Right.EditCategory)]
internal sealed class ImportRulesEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/rules/import");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body) || body.Rules is null)
        {
            return EndpointResult.BadRequest(new { code = "Categorisation.Rule.Invalid", message = "A rules array is required." });
        }

        var rules = body.Rules.Select(rule => new ImportRuleItem(rule.Pattern ?? rule.Token ?? "", rule.AccountingAccountId ?? rule.CategoryId, rule.CategoryName, rule.MatchType, rule.Priority, rule.MatchMode)).ToArray();
        var result = await sender.Send(new ImportRulesCommand(rules), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { importedCount = result.Value.ImportedCount, skippedCount = result.Value.SkippedCount })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record RuleBody(string? Pattern, string? Token, Guid? AccountingAccountId, Guid? CategoryId, string? CategoryName, string? MatchType, int? Priority, string? MatchMode);

    private sealed record Body(IReadOnlyList<RuleBody>? Rules);
}
