using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Application.Slices.ListSlips;

namespace FinanceApp.Documents.Adapters.Slices.ListSlips;

internal sealed class ListSlipsQueryHandler(ISlipStore slips) : IScopedQueryHandler<ListSlipsQuery, IReadOnlyList<SlipListItem>>
{
    public async Task<IReadOnlyList<SlipListItem>> Handle(ListSlipsQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var rows = await slips.ListAsync(scope.UserId.Value, cancellationToken);
        return rows.Select(slip => new SlipListItem(
            slip.Id.Value,
            slip.FileId,
            slip.Supplier,
            slip.CapturedOn,
            slip.Kind,
            slip.Cash,
            slip.Total,
            slip.Vat,
            slip.Discount,
            slip.Linked,
            slip.Lines.Select(line => new SlipLineItem(line.Id, line.Text, line.Amount, line.ChartId, line.Remainder)).ToArray(),
            slip.Pages.Select(page => new SlipPageItem(page.PageNumber, page.Role)).ToArray())).ToArray();
    }
}
