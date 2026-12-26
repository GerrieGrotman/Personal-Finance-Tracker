using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Domain.Slips;

namespace FinanceApp.Documents.Application.Slices.ImportSlipReference;

internal sealed class ImportSlipReferenceCommandHandler(ISlipStore slips, ICurrentUser user, IIdGenerator ids)
    : ICommandHandler<ImportSlipReferenceCommand, ImportSlipReferenceResult>
{
    internal static readonly DateOnly Undated = new(2000, 1, 1);

    public async Task<Result<ImportSlipReferenceResult>> Handle(ImportSlipReferenceCommand command, CancellationToken cancellationToken)
    {
        var imported = 0;
        var skipped = 0;
        foreach (var item in command.Slips)
        {
            var key = Key(item);
            var existing = await slips.FindByContentKeyAsync(user.Id.Value, key, cancellationToken);
            if (existing is null && !string.IsNullOrWhiteSpace(item.Link))
            {
                existing = await slips.FindByContentKeyAsync(user.Id.Value, item.Link.Trim(), cancellationToken);
            }

            if (existing is null && !string.IsNullOrWhiteSpace(item.ExternalPath))
            {
                existing = await slips.FindByContentKeyAsync(user.Id.Value, item.ExternalPath.Trim(), cancellationToken);
            }

            if (existing is null && !string.IsNullOrWhiteSpace(item.FileName))
            {
                existing = await slips.FindByContentKeyAsync(user.Id.Value, item.FileName.Trim(), cancellationToken);
            }

            if (existing is not null)
            {
                if (ApplyUpdate(existing, item))
                {
                    await slips.SaveAsync(existing, cancellationToken);
                    imported++;
                }
                else
                {
                    skipped++;
                }

                continue;
            }

            var captured = item.Date ?? Undated;
            var fileId = Clip(First(item.FileName, item.Link, item.ExternalPath, "reference"), 200);
            var slip = Slip.Capture(
                new SlipId(ids.NewGuid()),
                user.Id.Value,
                fileId,
                item.Supplier,
                captured,
                "slip",
                cash: false,
                item.Amount,
                0,
                0,
                [(ids.NewGuid(), item.Supplier, item.Amount)],
                false,
                ids.NewGuid(),
                item.CardLast4,
                [],
                null,
                null,
                Clip(key, 64));
            if (slip.IsFailure)
            {
                return slip.Error;
            }

            slip.Value.RememberReference(item.Link, item.ExternalPath, item.Notes, item.Bucket, key);
            if (item.TransactionId is Guid transactionId)
            {
                slip.Value.Match(transactionId);
            }

            await slips.AddAsync(slip.Value, cancellationToken);
            imported++;
        }

        await slips.CommitAsync(cancellationToken);
        return new ImportSlipReferenceResult(imported, skipped);
    }

    private static bool ApplyUpdate(Slip existing, ImportSlipItem item)
    {
        var changed = false;
        if (!string.IsNullOrWhiteSpace(item.Bucket)
            && !string.Equals(existing.Bucket, item.Bucket.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            existing.RememberReference(existing.ExternalLink, existing.ExternalPath, existing.Notes, item.Bucket, existing.ContentKey);
            changed = true;
        }

        if (item.TransactionId is Guid transactionId && existing.MatchedTransactionId != transactionId)
        {
            existing.Match(transactionId);
            changed = true;
        }

        return changed;
    }

    internal static string Key(ImportSlipItem item)
    {
        if (!string.IsNullOrWhiteSpace(item.Link))
        {
            return "link:" + item.Link.Trim();
        }

        if (!string.IsNullOrWhiteSpace(item.ExternalPath))
        {
            return "path:" + item.ExternalPath.Trim();
        }

        var date = (item.Date ?? Undated).ToString("yyyy-MM-dd");
        return Clip(string.Join('|', date, item.Supplier.Trim(), item.Amount.ToString("0.00"), item.FileName?.Trim() ?? ""), 200);
    }

    private static string First(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim() ?? "reference";

    private static string Clip(string value, int max) => value.Length <= max ? value : value[..max];
}
