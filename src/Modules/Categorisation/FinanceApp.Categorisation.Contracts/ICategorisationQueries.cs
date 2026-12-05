namespace FinanceApp.Categorisation.Contracts;

public sealed record CategoryCatalogueItem(Guid CategoryId, string Name, string Bucket);

public interface ICategorisationQueries
{
    Task<IReadOnlyList<CategoryCatalogueItem>> ListAsync(CancellationToken cancellationToken);
}
