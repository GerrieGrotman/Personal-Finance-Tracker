namespace FinanceApp.Categorisation.Contracts;

public sealed record TransactionToClassify(Guid TransactionId, Guid AccountId, string Description, decimal Amount);

public interface ICategorisationApi
{
    Task ClassifyAsync(IReadOnlyList<TransactionToClassify> rows, CancellationToken cancellationToken);
}
