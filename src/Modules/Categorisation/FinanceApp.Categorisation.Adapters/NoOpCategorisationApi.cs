using FinanceApp.Categorisation.Contracts;

namespace FinanceApp.Categorisation.Adapters;

internal sealed class NoOpCategorisationApi : ICategorisationApi
{
    public Task ClassifyAsync(IReadOnlyList<TransactionToClassify> rows, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
