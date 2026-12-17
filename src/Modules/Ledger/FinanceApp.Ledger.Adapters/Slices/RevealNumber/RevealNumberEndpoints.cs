using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Application.Ports;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Slices.RevealNumber;

/// <summary>Returns the full account number, decrypted, only when explicitly asked and only to the account's owner.</summary>
internal sealed class RevealAccountNumberEndpoint(LedgerDbContext db, ICurrentUser user, INumberProtector protector) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/accounts/{accountId}/number");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.Route.GetValueOrDefault("accountId"), out var id))
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Account.Invalid", message = "A valid account id is required." });
        }

        var row = await db.Accounts.AsNoTracking().FirstOrDefaultAsync(account => account.Id == id, cancellationToken);
        if (row is null || row.OwnerId != user.Id.Value)
        {
            return new EndpointResult { Status = 404, Body = new { code = "Ledger.Account.NotFound", message = "That account does not exist." } };
        }

        return Reveal.Of(row.EncryptedNumber, row.MaskedNumber, protector);
    }
}

/// <summary>Returns the full card number, decrypted, only when explicitly asked and only to the card's owner.</summary>
internal sealed class RevealCardNumberEndpoint(LedgerDbContext db, ICurrentUser user, INumberProtector protector) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/cards/{cardId}/number");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(request.Route.GetValueOrDefault("cardId"), out var id))
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Card.Invalid", message = "A valid card id is required." });
        }

        var row = await db.Cards.AsNoTracking().FirstOrDefaultAsync(card => card.Id == id, cancellationToken);
        if (row is null || row.OwnerId != user.Id.Value)
        {
            return new EndpointResult { Status = 404, Body = new { code = "Ledger.Card.NotFound", message = "That card does not exist." } };
        }

        return Reveal.Of(row.EncryptedNumber, "****" + row.Last4, protector);
    }
}

internal static class Reveal
{
    public static EndpointResult Of(string? encrypted, string masked, INumberProtector protector)
    {
        if (encrypted is null)
        {
            return new EndpointResult { Status = 404, Body = new { code = "Ledger.Number.NotStored", message = "No full number is stored for this one. Only the masked form is known.", masked } };
        }

        if (!protector.IsConfigured)
        {
            return new EndpointResult { Status = 409, Body = new { code = "Ledger.Number.EncryptionNotConfigured", message = "Number encryption is not configured." } };
        }

        return EndpointResult.Ok(new { number = protector.Unprotect(encrypted), masked });
    }
}
