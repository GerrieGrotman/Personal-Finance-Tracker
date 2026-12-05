using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Domain.Cards;

namespace FinanceApp.Ledger.Application.Slices.AddCard;

internal sealed class AddCardCommandHandler(
    IAccountRepository accounts,
    ICardRepository cards,
    IUnitOfWork unitOfWork,
    ICurrentUser user,
    IIdGenerator ids) : ICommandHandler<AddCardCommand, AddCardResult>
{
    public async Task<Result<AddCardResult>> Handle(AddCardCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.GetAsync(new AccountId(command.AccountId), cancellationToken);
        if (account is null || account.OwnerId != user.Id)
        {
            return CardErrors.NotOwned;
        }

        var card = Card.Add(new CardId(ids.NewGuid()), account.Id, account.OwnerId, command.Last4, command.Label);
        if (card.IsFailure)
        {
            return card.Error;
        }

        await cards.AddAsync(card.Value, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return new AddCardResult(card.Value.Id.Value);
    }
}
