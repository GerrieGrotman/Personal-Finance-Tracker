using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Domain.Accounts;

namespace FinanceApp.Ledger.Application.Slices.AddAccount;

internal sealed class AddAccountCommandHandler(
    IAccountRepository accounts,
    IUnitOfWork unitOfWork,
    IIntegrationEventOutbox outbox,
    ICurrentUser user,
    IClock clock,
    IIdGenerator ids,
    ICorrelationId correlation,
    INumberProtector protector) : ICommandHandler<AddAccountCommand, AddAccountResult>
{
    public async Task<Result<AddAccountResult>> Handle(AddAccountCommand command, CancellationToken cancellationToken)
    {
        var type = AccountTypes.Parse(command.Type);
        if (type.IsFailure)
        {
            return type.Error;
        }

        var now = clock.UtcNow;
        var opened = Account.Open(
            new AccountId(ids.NewGuid()),
            command.DisplayName,
            command.Institution,
            type.Value,
            command.MaskedNumber,
            command.OpeningBalance is decimal opening ? Money.Of(opening) : null,
            command.OpeningDate,
            user.Id,
            now);

        if (opened.IsFailure)
        {
            return opened.Error;
        }

        var account = opened.Value;
        if (account.FullNumber is not null && !protector.IsConfigured)
        {
            return new Error("Ledger.Account.EncryptionNotConfigured", "Full numbers cannot be stored until number encryption is configured.");
        }

        await accounts.AddAsync(account, cancellationToken);
        await outbox.EnqueueAsync(
            AccountChangedEventMapper.From(account, now, correlation.Current, ids.NewGuid()),
            cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return new AddAccountResult(account.Id.Value);
    }
}
