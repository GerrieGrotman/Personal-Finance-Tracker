using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.MarkMixedSupplier;

[RequiresRight(Right.EditCategory)]
internal sealed record MarkMixedSupplierCommand(string Token) : ICommand<MarkMixedSupplierResult>;

internal sealed record MarkMixedSupplierResult(string Token);
