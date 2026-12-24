using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Ledger.Domain.Transactions;

internal static class AllocationSplit
{
    public static readonly Guid UnallocatedId = Guid.Parse("00000000-0000-0000-0000-0000000000a1");

    public static readonly Error PercentOver = new("Ledger.Split.PercentOver", "Allocated percentages cannot exceed 100%.");

    public static readonly Error PercentInvalid = new("Ledger.Split.PercentInvalid", "A percentage must be between 0 and 100, with at most two decimal places.");

    public static readonly Error TotalMismatch = new("Ledger.Split.Total", "Allocations must add up to the transaction amount.");

    public static readonly Error NoteTooLong = new("Ledger.Split.NoteTooLong", "A work note is at most 200 characters.");

    public static readonly Error LinesRequired = new("Ledger.Split.LinesRequired", "A split needs at least one allocation line.");

    public static Result<IReadOnlyList<ResolvedAllocation>> Resolve(decimal transactionAmount, IReadOnlyList<SplitDraft> lines)
    {
        if (lines.Count == 0)
        {
            return LinesRequired;
        }

        foreach (var line in lines)
        {
            if (line.Note is { Length: > 200 })
            {
                return NoteTooLong;
            }
        }

        return lines.Any(line => line.Percentage is not null)
            ? ResolvePercentages(transactionAmount, lines)
            : ResolveAmounts(transactionAmount, lines);
    }

    public static decimal RemainingPercent(decimal transactionAmount, IReadOnlyList<ResolvedAllocation> lines)
    {
        var unallocated = lines.Where(line => line.AccountId == UnallocatedId).Sum(line => line.Amount);
        if (transactionAmount == 0)
        {
            return unallocated == 0 ? 0 : 100;
        }

        return decimal.Round(Math.Abs(unallocated) / Math.Abs(transactionAmount) * 100m, 2, MidpointRounding.AwayFromZero);
    }

    private static Result<IReadOnlyList<ResolvedAllocation>> ResolveAmounts(decimal transactionAmount, IReadOnlyList<SplitDraft> lines)
    {
        if (lines.Sum(line => line.Amount) != transactionAmount)
        {
            return TotalMismatch;
        }

        return lines.Select(line => new ResolvedAllocation(line.AccountId, line.Amount, line.Percentage, Clean(line.Note), line.SlipLineId)).ToArray();
    }

    private static Result<IReadOnlyList<ResolvedAllocation>> ResolvePercentages(decimal transactionAmount, IReadOnlyList<SplitDraft> lines)
    {
        var real = new List<SplitDraft>();
        foreach (var line in lines.Where(line => line.AccountId != UnallocatedId))
        {
            if (line.Percentage is not decimal percent)
            {
                return PercentInvalid;
            }

            if (percent < 0 || percent > 100 || decimal.Round(percent, 2, MidpointRounding.AwayFromZero) != percent)
            {
                return PercentInvalid;
            }

            if (percent == 0)
            {
                continue;
            }

            real.Add(line);
        }

        var allocatedPercent = real.Sum(line => line.Percentage!.Value);
        if (allocatedPercent > 100)
        {
            return PercentOver;
        }

        var sign = transactionAmount < 0 ? -1m : 1m;
        var totalCents = (long)decimal.Round(Math.Abs(transactionAmount) * 100m, 0, MidpointRounding.AwayFromZero);
        var resolved = new List<ResolvedAllocation>();
        foreach (var line in real)
        {
            var cents = (long)decimal.Round(totalCents * line.Percentage!.Value / 100m, 0, MidpointRounding.AwayFromZero);
            resolved.Add(new ResolvedAllocation(line.AccountId, sign * cents / 100m, line.Percentage, Clean(line.Note), line.SlipLineId));
        }

        var allocatedCents = resolved.Sum(line => (long)decimal.Round(Math.Abs(line.Amount) * 100m, 0, MidpointRounding.AwayFromZero));
        var remainderCents = totalCents - allocatedCents;
        if (allocatedPercent == 100 && remainderCents != 0 && resolved.Count > 0)
        {
            var largest = resolved
                .Select((line, index) => (line, index))
                .OrderByDescending(item => item.line.Percentage)
                .ThenByDescending(item => Math.Abs(item.line.Amount))
                .First();
            var adjusted = largest.line.Amount + sign * remainderCents / 100m;
            resolved[largest.index] = largest.line with { Amount = adjusted };
            remainderCents = 0;
        }

        if (allocatedPercent < 100)
        {
            var remainderPercent = decimal.Round(100m - allocatedPercent, 2, MidpointRounding.AwayFromZero);
            resolved.Add(new ResolvedAllocation(UnallocatedId, sign * remainderCents / 100m, remainderPercent, null, null));
        }

        if (resolved.Sum(line => line.Amount) != transactionAmount)
        {
            return TotalMismatch;
        }

        return resolved;
    }

    private static string? Clean(string? note) => string.IsNullOrWhiteSpace(note) ? null : note.Trim();
}

internal sealed record SplitDraft(Guid AccountId, decimal Amount, decimal? Percentage, string? Note, Guid? SlipLineId);

internal sealed record ResolvedAllocation(Guid AccountId, decimal Amount, decimal? Percentage, string? Note, Guid? SlipLineId);
