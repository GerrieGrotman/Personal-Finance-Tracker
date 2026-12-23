using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.Documents.Domain.Slips;

internal readonly record struct SlipId(Guid Value);

internal static class SlipErrors
{
    public static readonly Error FileRequired = new("Documents.Slip.FileRequired", "A Drive file id is required.");
    public static readonly Error TotalMismatch = new("Documents.Slip.TotalMismatch", "Lines plus VAT minus discount must equal the slip total.");
    public static readonly Error LineInvalid = new("Documents.Slip.LineInvalid", "Each line needs text and an amount.");
}

internal sealed class SlipLine
{
    public SlipLine(Guid id, string text, decimal amount, bool remainder)
    {
        Id = id;
        Text = text;
        Amount = amount;
        Remainder = remainder;
    }

    public Guid Id { get; }
    public string Text { get; }
    public decimal Amount { get; }
    public Guid? ChartId { get; private set; }
    public bool Remainder { get; }

    public void Allocate(Guid chartId) => ChartId = chartId;
}

internal sealed class Slip : AggregateRoot<SlipId>
{
    private readonly List<SlipLine> _lines;

    private Slip(SlipId id, Guid ownerId, string fileId, string supplier, DateOnly capturedOn, string kind, bool cash, decimal total, decimal vat, decimal discount, string? cardLast4, List<SlipLine> lines)
        : base(id)
    {
        OwnerId = ownerId;
        FileId = fileId;
        Supplier = supplier;
        CapturedOn = capturedOn;
        Kind = kind;
        Cash = cash;
        Total = total;
        Vat = vat;
        Discount = discount;
        CardLast4 = cardLast4;
        _lines = lines;
    }

    public Guid OwnerId { get; }
    public string FileId { get; }
    public string Supplier { get; }
    public DateOnly CapturedOn { get; }
    public string Kind { get; }
    public bool Cash { get; }
    public decimal Total { get; }
    public decimal Vat { get; }
    public decimal Discount { get; }
    public string? CardLast4 { get; }
    public Guid? MatchedTransactionId { get; private set; }
    public bool Linked => MatchedTransactionId is not null;
    public IReadOnlyList<SlipLine> Lines => _lines;

    public static Result<Slip> Capture(
        SlipId id,
        Guid ownerId,
        string fileId,
        string supplier,
        DateOnly capturedOn,
        string kind,
        bool cash,
        decimal total,
        decimal vat,
        decimal discount,
        IReadOnlyList<(Guid LineId, string Text, decimal Amount)> lines,
        bool partial,
        Guid remainderId,
        string? cardLast4 = null)
    {
        if (string.IsNullOrWhiteSpace(fileId))
        {
            return SlipErrors.FileRequired;
        }

        var built = new List<SlipLine>();
        if (lines.Count == 0)
        {
            built.Add(new SlipLine(remainderId, string.IsNullOrWhiteSpace(supplier) ? "Slip total" : supplier.Trim(), total - vat + discount, false));
        }
        else
        {
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.Text) || line.Amount == 0)
                {
                    return SlipErrors.LineInvalid;
                }

                built.Add(new SlipLine(line.LineId, line.Text.Trim(), line.Amount, false));
            }
        }

        var sum = built.Sum(line => line.Amount) + vat - discount;
        if (sum != total)
        {
            if (!partial)
            {
                return SlipErrors.TotalMismatch;
            }

            built.Add(new SlipLine(remainderId, "Remainder", total - vat + discount - built.Sum(line => line.Amount), true));
        }

        var normalisedKind = string.Equals(kind, "invoice", StringComparison.OrdinalIgnoreCase) ? "invoice" : "slip";
        return new Slip(id, ownerId, fileId.Trim(), supplier.Trim(), capturedOn, normalisedKind, cash, total, vat, discount, NormaliseLast4(cardLast4), built);
    }

    public void Match(Guid transactionId) => MatchedTransactionId = transactionId;

    public SlipLine? Line(Guid lineId) => _lines.FirstOrDefault(line => line.Id == lineId);

    internal static Slip Restore(
        SlipId id,
        Guid ownerId,
        string fileId,
        string supplier,
        DateOnly capturedOn,
        string kind,
        bool cash,
        decimal total,
        decimal vat,
        decimal discount,
        Guid? matched,
        IEnumerable<SlipLine> lines,
        string? cardLast4 = null)
    {
        var slip = new Slip(id, ownerId, fileId, supplier, capturedOn, kind, cash, total, vat, discount, cardLast4, lines.ToList());
        slip.MatchedTransactionId = matched;
        return slip;
    }

    private static string? NormaliseLast4(string? cardLast4)
    {
        if (string.IsNullOrWhiteSpace(cardLast4))
        {
            return null;
        }

        var digits = new string(cardLast4.Where(char.IsDigit).ToArray());
        return digits.Length >= 4 ? digits[^4..] : null;
    }
}
