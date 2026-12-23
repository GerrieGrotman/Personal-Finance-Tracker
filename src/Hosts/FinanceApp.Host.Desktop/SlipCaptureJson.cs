using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace FinanceApp.Host.Desktop;

internal static partial class SlipCaptureJson
{
    public static string FromOcr(string payload, string ocrOutput)
    {
        var fileId = FileId(payload, ocrOutput);
        if (ocrOutput.Contains("--- page ", StringComparison.Ordinal))
        {
            return FromPages(fileId, ocrOutput);
        }

        if (TryReadCapture(ocrOutput, fileId, out var json))
        {
            return json;
        }

        return FromText(fileId, ocrOutput);
    }

    private static bool TryReadCapture(string ocrOutput, string fileId, out string json)
    {
        json = "";
        var trimmed = ocrOutput.Trim();
        if (!trimmed.StartsWith('{'))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(trimmed);
            var root = document.RootElement;
            if (!root.TryGetProperty("total", out _) && !root.TryGetProperty("Total", out _))
            {
                return false;
            }

            var lines = ReadLines(root);
            var body = new Dictionary<string, object?>
            {
                ["fileId"] = ReadString(root, "fileId", "FileId") ?? fileId,
                ["supplier"] = ReadString(root, "supplier", "Supplier") ?? "",
                ["capturedOn"] = ReadString(root, "capturedOn", "CapturedOn"),
                ["kind"] = ReadString(root, "kind", "Kind") ?? "slip",
                ["cash"] = ReadBool(root, "cash", "Cash"),
                ["total"] = ReadDecimal(root, "total", "Total"),
                ["vat"] = ReadDecimal(root, "vat", "Vat"),
                ["discount"] = ReadDecimal(root, "discount", "Discount"),
                ["partial"] = ReadBool(root, "partial", "Partial"),
                ["cardLast4"] = Last4(ReadString(root, "cardLast4", "CardLast4")),
                ["lines"] = lines
            };
            json = JsonSerializer.Serialize(body);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string FromPages(string fileId, string ocrOutput)
    {
        var pages = new List<(int Number, string Role, string Text)>();
        var currentRole = "purchase";
        var currentNumber = 1;
        var buffer = new List<string>();
        foreach (var row in ocrOutput.Split('\n'))
        {
            var marker = PageMarker().Match(row.Trim());
            if (marker.Success)
            {
                if (buffer.Count > 0)
                {
                    pages.Add((currentNumber, currentRole, string.Join('\n', buffer)));
                    buffer.Clear();
                }

                currentNumber = int.Parse(marker.Groups[1].Value, CultureInfo.InvariantCulture);
                currentRole = marker.Groups[2].Value;
                continue;
            }

            buffer.Add(row);
        }

        if (buffer.Count > 0)
        {
            pages.Add((currentNumber, currentRole, string.Join('\n', buffer)));
        }

        var purchaseText = string.Join('\n', pages.Where(page => page.Role != "payment").Select(page => page.Text));
        var paymentText = string.Join('\n', pages.Where(page => page.Role == "payment").Select(page => page.Text));
        using var purchase = JsonDocument.Parse(FromText(fileId, purchaseText));
        decimal? paymentAmount = null;
        string? paymentLast4 = null;
        foreach (var row in paymentText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (TryLabelAmount(row, "total", out var paid) || TryLabelAmount(row, "amount", out paid))
            {
                paymentAmount = paid;
            }

            if (row.Contains("card", StringComparison.OrdinalIgnoreCase) || row.Contains('*'))
            {
                paymentLast4 ??= Last4(row);
            }
        }

        var root = purchase.RootElement;
        return JsonSerializer.Serialize(new
        {
            fileId,
            supplier = root.GetProperty("supplier").GetString(),
            capturedOn = root.GetProperty("capturedOn").GetString(),
            kind = root.GetProperty("kind").GetString(),
            cash = root.GetProperty("cash").GetBoolean(),
            total = paymentAmount ?? root.GetProperty("total").GetDecimal(),
            vat = root.GetProperty("vat").GetDecimal(),
            discount = root.GetProperty("discount").GetDecimal(),
            partial = root.GetProperty("partial").GetBoolean(),
            cardLast4 = paymentLast4 ?? root.GetProperty("cardLast4").GetString(),
            paymentAmount,
            paymentLast4,
            pages = pages.Select(page => new { pageNumber = page.Number, role = page.Role }),
            lines = root.GetProperty("lines")
        });
    }

    private static string FromText(string fileId, string text)
    {
        var rows = text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var supplier = rows.FirstOrDefault(row => !LooksLikeMeta(row)) ?? "";
        DateOnly? capturedOn = null;
        string? cardLast4 = null;
        decimal vat = 0;
        decimal discount = 0;
        decimal? total = null;
        var cash = text.Contains("cash", StringComparison.OrdinalIgnoreCase);
        var kind = text.Contains("invoice", StringComparison.OrdinalIgnoreCase) ? "invoice" : "slip";
        var lines = new List<(string Text, decimal Amount)>();
        foreach (var row in rows)
        {
            if (TryDate(row, out var date))
            {
                capturedOn ??= date;
            }

            if (row.Contains("card", StringComparison.OrdinalIgnoreCase) || row.Contains('*'))
            {
                cardLast4 ??= Last4(row);
            }
            if (TryLabelAmount(row, "vat", out var vatAmount))
            {
                vat = vatAmount;
                continue;
            }

            if (TryLabelAmount(row, "discount", out var discountAmount))
            {
                discount = discountAmount;
                continue;
            }

            if (TryLabelAmount(row, "total", out var totalAmount))
            {
                total = totalAmount;
                continue;
            }

            var match = LineAmount().Match(row);
            if (match.Success && !LooksLikeMeta(row))
            {
                lines.Add((match.Groups[1].Value.Trim(), ParseAmount(match.Groups[2].Value)));
            }
        }

        var lineSum = lines.Sum(line => line.Amount);
        var slipTotal = total ?? lineSum + vat - discount;
        var partial = lines.Count > 0 && lineSum + vat - discount != slipTotal;
        return JsonSerializer.Serialize(new
        {
            fileId,
            supplier,
            capturedOn = capturedOn?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            kind,
            cash,
            total = slipTotal,
            vat,
            discount,
            partial,
            cardLast4,
            lines = lines.Select(line => new { text = line.Text, amount = line.Amount })
        });
    }

    private static string FileId(string payload, string ocrOutput)
    {
        if (TryFileIdFromJson(payload, out var fromPayload))
        {
            return fromPayload;
        }

        if (TryFileIdFromJson(ocrOutput, out var fromOcr))
        {
            return fromOcr;
        }

        if (payload.Contains('/') || payload.Contains('\\'))
        {
            throw new InvalidOperationException("OCR payload must carry a Drive file id, not a local path.");
        }

        return payload.Trim();
    }

    private static bool TryFileIdFromJson(string text, out string fileId)
    {
        fileId = "";
        var trimmed = text.Trim();
        if (!trimmed.StartsWith('{'))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(trimmed);
            var value = ReadString(document.RootElement, "fileId", "FileId");
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            fileId = value;
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static List<object> ReadLines(JsonElement root)
    {
        if (!root.TryGetProperty("lines", out var lines) && !root.TryGetProperty("Lines", out lines))
        {
            return [];
        }

        var result = new List<object>();
        foreach (var line in lines.EnumerateArray())
        {
            var text = ReadString(line, "text", "Text") ?? "";
            var amount = ReadDecimal(line, "amount", "Amount");
            if (!string.IsNullOrWhiteSpace(text) && amount != 0)
            {
                result.Add(new { text, amount });
            }
        }

        return result;
    }

    private static string? ReadString(JsonElement element, string camel, string pascal) =>
        element.TryGetProperty(camel, out var value) || element.TryGetProperty(pascal, out value)
            ? value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString()
            : null;

    private static decimal ReadDecimal(JsonElement element, string camel, string pascal)
    {
        if (!(element.TryGetProperty(camel, out var value) || element.TryGetProperty(pascal, out value)))
        {
            return 0;
        }

        return value.ValueKind == JsonValueKind.Number ? value.GetDecimal() : ParseAmount(value.GetString() ?? "0");
    }

    private static bool ReadBool(JsonElement element, string camel, string pascal) =>
        (element.TryGetProperty(camel, out var value) || element.TryGetProperty(pascal, out value))
        && value.ValueKind is JsonValueKind.True;

    private static bool TryDate(string row, out DateOnly date)
    {
        date = default;
        var match = DateToken().Match(row);
        if (!match.Success)
        {
            return false;
        }

        if (DateOnly.TryParseExact(match.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
        {
            return true;
        }

        return DateOnly.TryParseExact(match.Value, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static bool TryLabelAmount(string row, string label, out decimal amount)
    {
        amount = 0;
        if (!row.Contains(label, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var match = AmountToken().Match(row);
        if (!match.Success)
        {
            return false;
        }

        amount = ParseAmount(match.Value);
        return true;
    }

    private static bool LooksLikeMeta(string row) =>
        TryDate(row, out _)
        || row.Contains("vat", StringComparison.OrdinalIgnoreCase)
        || row.Contains("discount", StringComparison.OrdinalIgnoreCase)
        || row.Contains("total", StringComparison.OrdinalIgnoreCase)
        || row.Contains("card", StringComparison.OrdinalIgnoreCase);

    private static string? Last4(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var digits = new string(value.Where(char.IsDigit).ToArray());
        return digits.Length >= 4 ? digits[^4..] : null;
    }

    private static decimal ParseAmount(string value) =>
        decimal.Parse(value.Replace(',', '.'), CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^(.+?)\s+(-?\d+[.,]\d{2})$")]
    private static partial Regex LineAmount();

    [GeneratedRegex(@"\d{4}-\d{2}-\d{2}|\d{2}/\d{2}/\d{4}")]
    private static partial Regex DateToken();

    [GeneratedRegex(@"-?\d+[.,]\d{2}")]
    private static partial Regex AmountToken();

    [GeneratedRegex(@"^--- page (\d+) (purchase|payment) ---$")]
    private static partial Regex PageMarker();
}
