namespace FinanceApp.Categorisation.Contracts;

public sealed record CategoryCatalogueItem(
    Guid CategoryId,
    string Name,
    string Bucket,
    string Group = "Household",
    string Kind = "expense",
    bool CountsInSpending = true,
    bool Farm = false,
    bool CapitalGains = false,
    bool Tax = false);

public interface ICategorisationQueries
{
    Task<IReadOnlyList<CategoryCatalogueItem>> ListAsync(CancellationToken cancellationToken);
}
