using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Domain.Access;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace FinanceApp.Identity.Adapters.Persistence;

internal sealed class FirstOwnerBootstrap(IdentityDbContext db, IConfiguration configuration, IIdGenerator ids) : IFirstOwnerBootstrap
{
    public async Task<AllowListEntry?> TryAdmitAsync(string subject, CancellationToken cancellationToken)
    {
        if (!string.Equals(configuration["Auth:BootstrapOwner"], "true", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (await db.Entries.AnyAsync(cancellationToken))
        {
            return null;
        }

        var created = AllowListEntry.Add(new EntryId(ids.NewGuid()), subject, "Owner");
        if (created.IsFailure)
        {
            return null;
        }

        var entry = created.Value;
        db.Entries.Add(new EntryRow { Id = entry.Id.Value, Subject = entry.Subject, Role = entry.Role });
        await db.SaveChangesAsync(cancellationToken);
        return entry;
    }
}
