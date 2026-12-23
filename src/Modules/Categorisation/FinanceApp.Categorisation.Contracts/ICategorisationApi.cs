namespace FinanceApp.Categorisation.Contracts;

public sealed record TransactionToClassify(Guid TransactionId, Guid AccountId, string Description, decimal Amount);

public interface ICategorisationApi
{
    Task ClassifyAsync(IReadOnlyList<TransactionToClassify> rows, CancellationToken cancellationToken);

    /// <summary>Proposes a learned item rule. It does not apply until the owner approves it.</summary>
    Task ProposeItemRuleAsync(string token, Guid chartId, CancellationToken cancellationToken);
}
