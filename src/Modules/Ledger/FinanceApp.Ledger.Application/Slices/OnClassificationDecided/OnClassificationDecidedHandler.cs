using FinanceApp.Categorisation.Contracts.Events;
using FinanceApp.Ledger.Application.Ports;

namespace FinanceApp.Ledger.Application.Slices.OnClassificationDecided;

internal sealed class OnClassificationDecidedHandler(ITransactionRepository transactions, IUnitOfWork unitOfWork)
{
    public async Task Handle(ClassificationDecidedEvent integrationEvent, CancellationToken cancellationToken)
    {
        var transaction = await transactions.GetAsync(integrationEvent.TransactionId, cancellationToken);
        if (transaction is null || transaction.CategoryId is not null)
        {
            return;
        }

        transaction.AssignCategory(integrationEvent.CategoryId);
        await transactions.SaveAsync(transaction, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}
