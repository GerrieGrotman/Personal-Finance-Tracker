using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Slices.MarkMixedSupplier;

internal sealed class MarkMixedSupplierCommandHandler(ICatalogue catalogue) : ICommandHandler<MarkMixedSupplierCommand, MarkMixedSupplierResult>
{
    public async Task<Result<MarkMixedSupplierResult>> Handle(MarkMixedSupplierCommand command, CancellationToken cancellationToken)
    {
        var supplier = MixedSupplier.Mark(command.Token);
        if (supplier.IsFailure)
        {
            return supplier.Error;
        }

        await catalogue.MarkMixedAsync(supplier.Value.Token, cancellationToken);
        await catalogue.CommitAsync(cancellationToken);
        return new MarkMixedSupplierResult(command.Token.Trim());
    }
}
