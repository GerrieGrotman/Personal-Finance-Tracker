using System.Globalization;
using System.Text;

namespace FinanceApp.Host.Desktop;

internal sealed record SlipPdfPage(string Path, string Role);

internal static class SlipPdf
{
    public static byte[] Assemble(IReadOnlyList<SlipPdfPage> pages, byte[]? existingPdf)
    {
        if (existingPdf is not null && IsPdf(existingPdf))
        {
            var existingPages = PageCount(existingPdf);
            var paymentAlreadyThere = pages.Any(page => string.Equals(page.Role, "payment", StringComparison.OrdinalIgnoreCase))
                && existingPages > 0
                && pages.Count(page => string.Equals(page.Role, "payment", StringComparison.OrdinalIgnoreCase)) > 0
                && pages.All(page => string.Equals(page.Role, "payment", StringComparison.OrdinalIgnoreCase));
            if (paymentAlreadyThere)
            {
                return existingPdf;
            }

            pages = pages.Where(page => !string.Equals(page.Role, "payment", StringComparison.OrdinalIgnoreCase) || existingPages == 0).ToArray();
        }

        if (pages.Count == 0)
        {
            if (existingPdf is null || !IsPdf(existingPdf))
            {
                throw new InvalidOperationException("A slip PDF needs at least one page.");
            }

            return existingPdf;
        }

        var images = pages.Select(page => SlipPhoto.ToJpeg(page.Path)).ToArray();
        if (existingPdf is not null && IsPdf(existingPdf))
        {
            return AppendJpegs(existingPdf, images);
        }

        return FromJpegs(images);
    }

    public static bool IsPdf(byte[] bytes) =>
        bytes.Length >= 4 && bytes[0] == (byte)'%' && bytes[1] == (byte)'P' && bytes[2] == (byte)'D' && bytes[3] == (byte)'F';

    public static int PageCount(byte[] pdf)
    {
        var text = Encoding.ASCII.GetString(pdf);
        var count = 0;
        var index = 0;
        while ((index = text.IndexOf("/Type /Page", index, StringComparison.Ordinal)) >= 0)
        {
            if (!text.AsSpan(index).StartsWith("/Type /Pages"))
            {
                count++;
            }

            index += 11;
        }

        return count;
    }

    private static byte[] FromJpegs(IReadOnlyList<byte[]> images)
    {
        var objects = new List<byte[]>();
        var kids = new List<int>();
        objects.Add("% catalog placeholder"u8.ToArray());
        objects.Add("% pages placeholder"u8.ToArray());
        foreach (var image in images)
        {
            var (width, height) = JpegSize(image);
            var pageId = objects.Count + 1;
            var contentId = pageId + 1;
            var imageId = pageId + 2;
            kids.Add(pageId);
            objects.Add(Encoding.ASCII.GetBytes($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {width} {height}] /Contents {contentId} 0 R /Resources << /XObject << /Im0 {imageId} 0 R >> >> >>"));
            var draw = Encoding.ASCII.GetBytes($"q {width} 0 0 {height} 0 0 cm /Im0 Do Q");
            objects.Add(StreamObject(draw));
            objects.Add(ImageObject(image, width, height));
        }

        objects[0] = Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>");
        objects[1] = Encoding.ASCII.GetBytes($"<< /Type /Pages /Kids [{string.Join(" ", kids.Select(id => id + " 0 R"))}] /Count {kids.Count} >>");
        return WritePdf(objects);
    }

    private static byte[] AppendJpegs(byte[] pdf, IReadOnlyList<byte[]> images)
    {
        if (images.Count == 0)
        {
            return pdf;
        }

        var text = Encoding.ASCII.GetString(pdf);
        var start = text.LastIndexOf("startxref", StringComparison.Ordinal);
        if (start < 0)
        {
            throw new InvalidOperationException("The existing PDF cannot take an extra payment page.");
        }

        var xrefAt = int.Parse(text[(start + 9)..].Trim().Split('\n', '\r')[0], CultureInfo.InvariantCulture);
        var size = ReadInt(text, "/Size");
        var root = ReadRef(text, "/Root");
        var pagesRef = FindPagesObject(text);
        var kids = ReadKids(text, pagesRef);
        var objects = new List<(int Id, byte[] Body)>();
        var next = size;
        foreach (var image in images)
        {
            var (width, height) = JpegSize(image);
            var pageId = next++;
            var contentId = next++;
            var imageId = next++;
            kids.Add(pageId);
            objects.Add((pageId, Encoding.ASCII.GetBytes($"<< /Type /Page /Parent {pagesRef} 0 R /MediaBox [0 0 {width} {height}] /Contents {contentId} 0 R /Resources << /XObject << /Im0 {imageId} 0 R >> >> >>")));
            objects.Add((contentId, StreamObject(Encoding.ASCII.GetBytes($"q {width} 0 0 {height} 0 0 cm /Im0 Do Q"))));
            objects.Add((imageId, ImageObject(image, width, height)));
        }

        objects.Add((pagesRef, Encoding.ASCII.GetBytes($"<< /Type /Pages /Kids [{string.Join(" ", kids.Select(id => id + " 0 R"))}] /Count {kids.Count} >>")));
        using var output = new MemoryStream();
        output.Write(pdf);
        if (pdf[^1] != (byte)'\n')
        {
            output.WriteByte((byte)'\n');
        }

        var offsets = new Dictionary<int, long>();
        foreach (var (id, body) in objects)
        {
            offsets[id] = output.Position;
            WriteAscii(output, $"{id} 0 obj\n");
            output.Write(body);
            WriteAscii(output, "\nendobj\n");
        }

        var xref = output.Position;
        WriteAscii(output, "xref\n");
        WriteAscii(output, $"0 1\n0000000000 65535 f \n");
        foreach (var id in offsets.Keys.OrderBy(id => id))
        {
            WriteAscii(output, $"{id} 1\n{offsets[id]:D10} 00000 n \n");
        }

        WriteAscii(output, $"trailer\n<< /Size {next} /Root {root} /Prev {xrefAt} >>\nstartxref\n{xref}\n%%EOF\n");
        return output.ToArray();
    }

    private static byte[] WritePdf(IReadOnlyList<byte[]> objects)
    {
        using var output = new MemoryStream();
        WriteAscii(output, "%PDF-1.4\n");
        var offsets = new List<long>();
        for (var i = 0; i < objects.Count; i++)
        {
            offsets.Add(output.Position);
            WriteAscii(output, $"{i + 1} 0 obj\n");
            output.Write(objects[i]);
            WriteAscii(output, "\nendobj\n");
        }

        var xref = output.Position;
        WriteAscii(output, $"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            WriteAscii(output, $"{offset:D10} 00000 n \n");
        }

        WriteAscii(output, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return output.ToArray();
    }

    private static byte[] StreamObject(byte[] content)
    {
        using var output = new MemoryStream();
        WriteAscii(output, $"<< /Length {content.Length} >>\nstream\n");
        output.Write(content);
        WriteAscii(output, "\nendstream");
        return output.ToArray();
    }

    private static byte[] ImageObject(byte[] jpeg, int width, int height)
    {
        using var output = new MemoryStream();
        WriteAscii(output, $"<< /Type /XObject /Subtype /Image /Width {width} /Height {height} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {jpeg.Length} >>\nstream\n");
        output.Write(jpeg);
        WriteAscii(output, "\nendstream");
        return output.ToArray();
    }

    private static (int Width, int Height) JpegSize(byte[] jpeg)
    {
        var i = 2;
        while (i + 8 < jpeg.Length)
        {
            if (jpeg[i] != 0xFF)
            {
                i++;
                continue;
            }

            var marker = jpeg[i + 1];
            if (marker is 0xC0 or 0xC1 or 0xC2)
            {
                var height = (jpeg[i + 5] << 8) | jpeg[i + 6];
                var width = (jpeg[i + 7] << 8) | jpeg[i + 8];
                return (width, height);
            }

            var length = (jpeg[i + 2] << 8) | jpeg[i + 3];
            i += 2 + length;
        }

        throw new InvalidOperationException("The JPEG page has no size.");
    }

    private static int FindPagesObject(string text)
    {
        var index = text.IndexOf("/Type /Pages", StringComparison.Ordinal);
        if (index < 0)
        {
            throw new InvalidOperationException("The existing PDF has no page tree.");
        }

        var obj = text.LastIndexOf(" obj", index, StringComparison.Ordinal);
        var line = text.LastIndexOf('\n', obj);
        var header = text[(line + 1)..obj].Trim();
        return int.Parse(header.Split(' ')[0], CultureInfo.InvariantCulture);
    }

    private static List<int> ReadKids(string text, int pagesRef)
    {
        var marker = $"{pagesRef} 0 obj";
        var start = text.IndexOf(marker, StringComparison.Ordinal);
        var kidsAt = text.IndexOf("/Kids", start, StringComparison.Ordinal);
        var open = text.IndexOf('[', kidsAt);
        var close = text.IndexOf(']', open);
        return text[(open + 1)..close]
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(part => int.TryParse(part, out _))
            .Select(int.Parse)
            .ToList();
    }

    private static int ReadInt(string text, string key)
    {
        var index = text.LastIndexOf(key, StringComparison.Ordinal);
        var digits = new string(text[(index + key.Length)..].SkipWhile(ch => !char.IsDigit(ch)).TakeWhile(char.IsDigit).ToArray());
        return int.Parse(digits, CultureInfo.InvariantCulture);
    }

    private static string ReadRef(string text, string key)
    {
        var index = text.LastIndexOf(key, StringComparison.Ordinal);
        var slice = text[(index + key.Length)..].Trim();
        var parts = slice.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts[0] + " " + parts[1] + " R";
    }

    private static void WriteAscii(Stream stream, string text) =>
        stream.Write(Encoding.ASCII.GetBytes(text));
}
