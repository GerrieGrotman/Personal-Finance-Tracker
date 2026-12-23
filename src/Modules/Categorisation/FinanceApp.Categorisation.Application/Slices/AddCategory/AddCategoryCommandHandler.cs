using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Slices.AddCategory;

internal sealed class AddCategoryCommandHandler(ICatalogue catalogue, IIdGenerator ids) : ICommandHandler<AddCategoryCommand, AddCategoryResult>
{
    public async Task<Result<AddCategoryResult>> Handle(AddCategoryCommand command, CancellationToken cancellationToken)
    {
        var category = Category.Create(new CategoryId(ids.NewGuid()), command.Name, command.Bucket, command.Group);
        if (category.IsFailure)
        {
            return category.Error;
        }

        await catalogue.AddCategoryAsync(category.Value, cancellationToken);
        await catalogue.CommitAsync(cancellationToken);
        return new AddCategoryResult(category.Value.Id.Value);
    }
}
