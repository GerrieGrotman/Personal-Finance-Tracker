using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Documents.Application.Slices.AllocateSlipLine;

[RequiresRight(Right.EditCategory)]
internal sealed record AllocateSlipLineCommand(Guid SlipId, Guid LineId, Guid ChartId) : ICommand<AllocateSlipLineResult>;

internal sealed record AllocateSlipLineResult(Guid LineId, Guid ChartId);
