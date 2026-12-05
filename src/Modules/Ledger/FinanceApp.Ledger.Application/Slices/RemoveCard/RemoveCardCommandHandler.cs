using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Domain.Cards;

namespace FinanceApp.Ledger.Application.Slices.RemoveCard;

internal sealed class RemoveCardCommandHandler(ICardRepository cards, IUnitOfWork unitOfWork, ICurrentUser user)
    : ICommandHandler<RemoveCardCommand, RemoveCardResult>
{
    public async Task<Result<RemoveCardResult>> Handle(RemoveCardCommand command, CancellationToken cancellationToken)
    {
        var card = await cards.GetAsync(new CardId(command.CardId), cancellationToken);
        if (card is null)
        {
            return CardErrors.NotFound;
        }

        if (card.OwnerId != user.Id)
        {
            return CardErrors.NotOwned;
        }

        var removed = card.Remove();
        if (removed.IsFailure)
        {
            return removed.Error;
        }

        await cards.SaveAsync(card, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return new RemoveCardResult(card.Id.Value);
    }
}
