using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Persistence;

internal sealed class LedgerOutboxDrainer(LedgerDbContext db, IEnumerable<IOutboxMessageHandler> handlers, IClock clock) : IModuleOutbox
{
    public async Task<int> DrainAsync(CancellationToken cancellationToken)
    {
        var pending = await db.Outbox.Where(row => row.Status == 0).ToListAsync(cancellationToken);
        var delivered = 0;
        foreach (var row in pending)
        {
            try
            {
                foreach (var handler in handlers.Where(handler => handler.EventType == row.Type))
                {
                    await handler.HandleAsync(row.Payload, cancellationToken);
                }

                row.Status = 1;
                row.ProcessedUtc = clock.UtcNow;
                row.LastError = null;
                delivered++;
            }
            catch (Exception ex)
            {
                row.Attempts++;
                row.LastError = ex.Message;
                if (row.Attempts >= 5)
                {
                    row.Status = 2;
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return delivered;
    }
}
