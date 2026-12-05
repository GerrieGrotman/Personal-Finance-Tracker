using FinanceApp.Categorisation.Contracts.Events;

namespace FinanceApp.Categorisation.Adapters;

internal sealed class NoOpClassificationDecidedHandler : IClassificationDecidedHandler
{
    public Task HandleAsync(ClassificationDecidedEvent integrationEvent, CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
