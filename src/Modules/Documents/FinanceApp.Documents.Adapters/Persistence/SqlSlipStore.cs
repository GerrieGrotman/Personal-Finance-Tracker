using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Contracts;
using FinanceApp.Documents.Domain.Slips;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Documents.Adapters.Persistence;

internal sealed class SqlSlipStore(DocumentsDbContext db) : ISlipStore, IDocumentsQueries
{
    public Task AddAsync(Slip slip, CancellationToken cancellationToken)
    {
        db.Slips.Add(ToRow(slip));
        return Task.CompletedTask;
    }

    public async Task<Slip?> GetAsync(Guid slipId, CancellationToken cancellationToken)
    {
        var row = await db.Slips.Include(slip => slip.Lines).Include(slip => slip.Pages).FirstOrDefaultAsync(slip => slip.Id == slipId, cancellationToken);
        return row is null ? null : Restore(row);
    }

    public async Task SaveAsync(Slip slip, CancellationToken cancellationToken)
    {
        var row = await db.Slips.Include(item => item.Lines).Include(item => item.Pages).FirstAsync(item => item.Id == slip.Id.Value, cancellationToken);
        row.MatchedTransactionId = slip.MatchedTransactionId;
        row.FileId = slip.FileId;
        db.SlipPages.RemoveRange(row.Pages);
        row.Pages = slip.Pages.Select(page => new SlipPageRow
        {
            Id = page.Id,
            SlipId = slip.Id.Value,
            PageNumber = page.PageNumber,
            Role = page.Role
        }).ToList();
        foreach (var line in slip.Lines)
        {
            var stored = row.Lines.First(item => item.Id == line.Id);
            stored.AccountId = line.ChartId;
        }
    }

    public async Task<IReadOnlyList<Slip>> ListAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var rows = await db.Slips.AsNoTracking().Include(slip => slip.Lines).Include(slip => slip.Pages).Where(slip => slip.OwnerId == ownerId).OrderByDescending(slip => slip.CapturedOn).ToListAsync(cancellationToken);
        return rows.Select(Restore).ToArray();
    }

    public async Task<SlipMatchSource?> ReadMatchSourceAsync(Guid slipId, CancellationToken cancellationToken)
    {
        var row = await db.Slips.AsNoTracking().FirstOrDefaultAsync(slip => slip.Id == slipId, cancellationToken);
        return row is null
            ? null
            : new SlipMatchSource(row.Id, row.OwnerId, row.Supplier, row.CapturedOn, row.Total, row.Cash, row.MatchedTransactionId is not null, row.CardLast4);
    }

    public Task CommitAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<CashSlipLine>> CashLinesAsync(Guid ownerId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var slips = await db.Slips.AsNoTracking().Include(slip => slip.Lines)
            .Where(slip => slip.OwnerId == ownerId && slip.Cash && slip.MatchedTransactionId == null && slip.CapturedOn >= from && slip.CapturedOn <= to)
            .ToListAsync(cancellationToken);
        return slips.SelectMany(slip => slip.Lines.Select(line => new CashSlipLine(slip.Id, line.Id, slip.OwnerId, slip.CapturedOn, line.LineText, line.Amount, line.AccountId))).ToArray();
    }

    public async Task<IReadOnlyList<RemainderSlipLine>> RemaindersAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var slips = await db.Slips.AsNoTracking().Include(slip => slip.Lines).Where(slip => slip.OwnerId == ownerId).ToListAsync(cancellationToken);
        return slips.SelectMany(slip => slip.Lines.Where(line => line.Remainder && line.AccountId is null).Select(line => new RemainderSlipLine(slip.Id, line.Id, slip.CapturedOn, line.LineText, line.Amount))).ToArray();
    }

    private static SlipRow ToRow(Slip slip) => new()
    {
        Id = slip.Id.Value,
        OwnerId = slip.OwnerId,
        FileId = slip.FileId,
        Supplier = slip.Supplier,
        CapturedOn = slip.CapturedOn,
        Kind = slip.Kind,
        Cash = slip.Cash,
        Total = slip.Total,
        Vat = slip.Vat,
        Discount = slip.Discount,
        CardLast4 = slip.CardLast4,
        Lines = slip.Lines.Select(line => new SlipLineRow
        {
            Id = line.Id,
            SlipId = slip.Id.Value,
            LineText = line.Text,
            Amount = line.Amount,
            AccountId = line.ChartId,
            Remainder = line.Remainder
        }).ToList(),
        Pages = slip.Pages.Select(page => new SlipPageRow
        {
            Id = page.Id,
            SlipId = slip.Id.Value,
            PageNumber = page.PageNumber,
            Role = page.Role
        }).ToList()
    };

    private static Slip Restore(SlipRow row)
    {
        var lines = row.Lines.Select(line =>
        {
            var restored = new SlipLine(line.Id, line.LineText, line.Amount, line.Remainder);
            if (line.AccountId is Guid chartId)
            {
                restored.Allocate(chartId);
            }

            return restored;
        });
        var pages = row.Pages.OrderBy(page => page.PageNumber).Select(page => new SlipPage(page.Id, page.PageNumber, page.Role));
        return Slip.Restore(new SlipId(row.Id), row.OwnerId, row.FileId, row.Supplier, row.CapturedOn, row.Kind, row.Cash, row.Total, row.Vat, row.Discount, row.MatchedTransactionId, lines, row.CardLast4, pages);
    }
}
