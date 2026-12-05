using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Slices.AddArea;

internal sealed class AddAreaCommandHandler(ICatalogue catalogue, IIdGenerator ids) : ICommandHandler<AddAreaCommand, AddAreaResult>
{
    public async Task<Result<AddAreaResult>> Handle(AddAreaCommand command, CancellationToken cancellationToken)
    {
        var area = Area.Create(new AreaId(ids.NewGuid()), command.Name);
        if (area.IsFailure)
        {
            return area.Error;
        }

        await catalogue.AddAreaAsync(area.Value, cancellationToken);
        await catalogue.CommitAsync(cancellationToken);
        return new AddAreaResult(area.Value.Id.Value);
    }
}
