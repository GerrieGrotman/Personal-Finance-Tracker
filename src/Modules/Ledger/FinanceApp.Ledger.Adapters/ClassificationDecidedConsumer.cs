using FinanceApp.Categorisation.Contracts.Events;
using FinanceApp.Ledger.Application.Slices.OnClassificationDecided;

namespace FinanceApp.Ledger.Adapters;

internal sealed class ClassificationDecidedConsumer(OnClassificationDecidedHandler handler) : IClassificationDecidedHandler
{
    public Task HandleAsync(ClassificationDecidedEvent integrationEvent, CancellationToken cancellationToken) =>
        handler.Handle(integrationEvent, cancellationToken);
}
