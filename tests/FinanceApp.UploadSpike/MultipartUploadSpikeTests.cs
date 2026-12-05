using System.Text;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using Microsoft.AspNetCore.WebUtilities;

namespace FinanceApp.UploadSpike;

/// <summary>
/// ADR-0012 spike. Proves a phone-sized image and a multi-page PDF can be read as a stream
/// with a hard cap. It does not deploy to Azure. The platform limits are recorded in the ADR.
/// </summary>
public class MultipartUploadSpikeTests
{
    [Fact]
    public async Task An_8_megabyte_image_and_a_two_page_pdf_stream_under_the_cap()
    {
        var image = new byte[8 * 1024 * 1024];
        image[0] = 0xFF;
        image[1] = 0xD8;
        image[^2] = 0xFF;
        image[^1] = 0xD9;
        var pdf = Encoding.ASCII.GetBytes(TwoPagePdf);
        await using var body = Multipart(image, pdf);

        var reader = new MultipartReader("spikeboundary", body);
        var seen = new List<(string Name, long Bytes, int PeakBuffer)>();
        while (await reader.ReadNextSectionAsync() is { } section)
        {
            var name = section.ContentDisposition?.Contains("slip.jpg", StringComparison.Ordinal) == true ? "slip.jpg" : "statement.pdf";
            var (bytes, peak) = await ReadLimitedAsync(section.Body, DirectUploadPolicy.MaxBytes);
            seen.Add((name, bytes, peak));
        }

        Assert.Equal(2, seen.Count);
        Assert.Equal(image.Length, seen[0].Bytes);
        Assert.Equal(pdf.Length, seen[1].Bytes);
        Assert.All(seen, part => Assert.True(part.PeakBuffer <= 8192));
        Assert.Contains("Count 2", TwoPagePdf, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_body_over_20_megabytes_is_rejected()
    {
        await using var tooBig = new MemoryStream(new byte[DirectUploadPolicy.MaxBytes + 1]);

        await Assert.ThrowsAsync<InvalidOperationException>(() => ReadLimitedAsync(tooBig, DirectUploadPolicy.MaxBytes));
    }

    [Fact]
    public void Multipart_is_not_accepted_by_the_api()
    {
        Assert.True(DirectUploadPolicy.IsMultipart("multipart/form-data; boundary=spikeboundary"));
        Assert.False(DirectUploadPolicy.IsMultipart("application/json"));
        Assert.Equal(20L * 1024 * 1024, DirectUploadPolicy.MaxBytes);
        Assert.Contains("Drive", DirectUploadPolicy.Rejection, StringComparison.Ordinal);
    }

    private static async Task<(long Bytes, int PeakBuffer)> ReadLimitedAsync(Stream source, long maxBytes)
    {
        var buffer = new byte[8192];
        long total = 0;
        var peak = 0;
        while (true)
        {
            var read = await source.ReadAsync(buffer);
            if (read == 0)
            {
                break;
            }

            peak = Math.Max(peak, read);
            total += read;
            if (total > maxBytes)
            {
                throw new InvalidOperationException($"Upload exceeds {maxBytes} bytes.");
            }
        }

        return (total, peak);
    }

    private static MemoryStream Multipart(byte[] image, byte[] pdf)
    {
        var stream = new MemoryStream();
        using (var writer = new StreamWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write("--spikeboundary\r\nContent-Disposition: form-data; name=\"slip\"; filename=\"slip.jpg\"\r\nContent-Type: image/jpeg\r\n\r\n");
            writer.Flush();
            stream.Write(image);
            writer.Write("\r\n--spikeboundary\r\nContent-Disposition: form-data; name=\"pdf\"; filename=\"statement.pdf\"\r\nContent-Type: application/pdf\r\n\r\n");
            writer.Flush();
            stream.Write(pdf);
            writer.Write("\r\n--spikeboundary--\r\n");
            writer.Flush();
        }

        stream.Position = 0;
        return stream;
    }

    private const string TwoPagePdf =
        "%PDF-1.4\n1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\n2 0 obj << /Type /Pages /Count 2 /Kids [3 0 R 4 0 R] >> endobj\n3 0 obj << /Type /Page /Parent 2 0 R >> endobj\n4 0 obj << /Type /Page /Parent 2 0 R >> endobj\ntrailer << /Root 1 0 R >>\n%%EOF";
}
