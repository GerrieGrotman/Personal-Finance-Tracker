using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.AddArea;

[RequiresRight(Right.EditCategory)]
internal sealed record AddAreaCommand(string Name) : ICommand<AddAreaResult>;

internal sealed record AddAreaResult(Guid AreaId);
