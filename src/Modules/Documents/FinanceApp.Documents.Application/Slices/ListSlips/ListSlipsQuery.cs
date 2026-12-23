using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Documents.Application.Slices.ListSlips;

[RequiresRight(Right.View)]
internal sealed record ListSlipsQuery : IQuery<IReadOnlyList<SlipListItem>>
{
    public static readonly ListSlipsQuery Instance = new();
}

internal sealed record SlipLineItem(Guid LineId, string Text, decimal Amount, Guid? ChartId, bool Remainder);

internal sealed record SlipPageItem(int PageNumber, string Role);

internal sealed record SlipListItem(
    Guid SlipId,
    string FileId,
    string Supplier,
    DateOnly CapturedOn,
    string Kind,
    bool Cash,
    decimal Total,
    decimal Vat,
    decimal Discount,
    bool Linked,
    IReadOnlyList<SlipLineItem> Lines,
    IReadOnlyList<SlipPageItem> Pages);
