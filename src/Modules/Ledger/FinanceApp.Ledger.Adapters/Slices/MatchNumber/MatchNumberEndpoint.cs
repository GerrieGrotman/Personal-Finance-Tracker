using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Domain.Accounts;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Slices.MatchNumber;

internal sealed record MatchNumberRequest(string Number, string? Kind = null, string? Institution = null);

/// <summary>
/// Resolves a number seen on a statement or slip, often masked (****9114 or just 9114), to a stored account or card
/// by its last four digits, narrowed by a bank/institution hint when one is given.
/// status is "matched", "ambiguous" or "none"; anything but "matched" needs review.
/// </summary>
internal sealed class MatchNumberEndpoint(LedgerDbContext db, ICurrentUser user) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/numbers/match");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out MatchNumberRequest? body) || string.IsNullOrWhiteSpace(body.Number))
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Match.Invalid", message = "A JSON body with a number is required." });
        }

        var digits = NumberForms.Digits(body.Number);
        if (digits.Length < 4)
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Match.Invalid", message = "At least the last four digits are required." });
        }

        var last4 = digits[^4..];
        var owner = user.Id.Value;
        var kind = body.Kind?.Trim().ToLowerInvariant();
        var hint = body.Institution?.Trim();
        var candidates = new List<Candidate>();

        if (kind is null or "account")
        {
            var accounts = await db.Accounts.AsNoTracking().Where(row => row.OwnerId == owner).ToListAsync(cancellationToken);
            candidates.AddRange(accounts
                .Where(row => (row.Last4 ?? NumberForms.Last4(NumberForms.Digits(row.MaskedNumber))) == last4)
                .Select(row => new Candidate("account", row.Id, row.DisplayName, row.Institution, "****" + last4)));
        }

        if (kind is null or "card")
        {
            var cards = await db.Cards.AsNoTracking().Where(row => row.OwnerId == owner && row.IsActive && row.Last4 == last4).ToListAsync(cancellationToken);
            var accountIds = cards.Select(card => card.AccountId).Distinct().ToList();
            var institutions = await db.Accounts.AsNoTracking().Where(row => accountIds.Contains(row.Id)).ToDictionaryAsync(row => row.Id, row => row.Institution, cancellationToken);
            candidates.AddRange(cards.Select(card => new Candidate("card", card.Id, card.Label, institutions.GetValueOrDefault(card.AccountId, ""), "****" + card.Last4)));
        }

        if (!string.IsNullOrWhiteSpace(hint) && candidates.Count > 1)
        {
            var narrowed = candidates.Where(c => c.Institution.Contains(hint, StringComparison.OrdinalIgnoreCase) || hint.Contains(c.Institution, StringComparison.OrdinalIgnoreCase) && c.Institution.Length > 0).ToList();
            if (narrowed.Count > 0)
            {
                candidates = narrowed;
            }
        }

        var status = candidates.Count switch
        {
            1 => "matched",
            0 => "none",
            _ => "ambiguous"
        };

        return EndpointResult.Ok(new
        {
            status,
            needsReview = status != "matched",
            last4,
            match = candidates.Count == 1 ? candidates[0] : null,
            candidates
        });
    }

    private sealed record Candidate(string Kind, Guid Id, string Name, string Institution, string Masked);
}
