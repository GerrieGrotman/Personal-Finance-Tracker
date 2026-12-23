using System.Text.Json;

namespace FinanceApp.Host.Desktop;

internal sealed record PreparedSlipPdf(string FileId, string OcrText, string PdfPath);

internal static class SlipPdfJob
{
    public static async Task<PreparedSlipPdf> PrepareAsync(string payload, ISlipOcr ocr, CancellationToken cancellationToken)
    {
        if (!TryReadJob(payload, out var job))
        {
            var text = await ocr.ReadAsync(payload, cancellationToken);
            return new PreparedSlipPdf(payload, text, payload);
        }

        var pages = job.Pages;
        byte[]? existing = null;
        if (!string.IsNullOrWhiteSpace(job.PdfPath) && File.Exists(job.PdfPath))
        {
            existing = await File.ReadAllBytesAsync(job.PdfPath, cancellationToken);
        }

        var pdfBytes = SlipPdf.Assemble(pages, existing);
        var pdfPath = Path.Combine(Path.GetTempPath(), "slip-" + Guid.NewGuid().ToString("N") + ".pdf");
        await File.WriteAllBytesAsync(pdfPath, pdfBytes, cancellationToken);
        var fileId = job.FileId;
        if (string.IsNullOrWhiteSpace(fileId))
        {
            fileId = await DrivePdfUpload.SaveAsync(pdfBytes, cancellationToken);
        }

        var ocrText = await ReadPagesAsync(job, pdfPath, ocr, cancellationToken);
        return new PreparedSlipPdf(fileId, ocrText, pdfPath);
    }

    private static async Task<string> ReadPagesAsync(SlipPdfPayload job, string pdfPath, ISlipOcr ocr, CancellationToken cancellationToken)
    {
        if (job.Pages.Count == 0)
        {
            var pdfText = await ocr.ReadAsync(pdfPath, cancellationToken);
            return pdfText;
        }

        var parts = new List<string>();
        var number = 1;
        if (!string.IsNullOrWhiteSpace(job.PdfPath))
        {
            parts.Add("--- page " + number + " purchase ---");
            parts.Add(await ocr.ReadAsync(job.PdfPath, cancellationToken));
            number++;
        }

        foreach (var page in job.Pages)
        {
            parts.Add("--- page " + number + " " + page.Role + " ---");
            parts.Add(await ocr.ReadAsync(page.Path, cancellationToken));
            number++;
        }

        return string.Join('\n', parts);
    }

    private static bool TryReadJob(string payload, out SlipPdfPayload job)
    {
        job = new SlipPdfPayload("", null, []);
        var trimmed = payload.Trim();
        if (!trimmed.StartsWith('{'))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(trimmed);
            var root = document.RootElement;
            var fileId = root.TryGetProperty("fileId", out var id) ? id.GetString() ?? "" : "";
            var pdf = root.TryGetProperty("pdf", out var pdfPath) ? pdfPath.GetString() : null;
            var pages = new List<SlipPdfPage>();
            if (root.TryGetProperty("pages", out var pageList))
            {
                foreach (var page in pageList.EnumerateArray())
                {
                    var path = page.GetProperty("path").GetString() ?? "";
                    var role = page.TryGetProperty("role", out var roleValue) ? roleValue.GetString() ?? "purchase" : "purchase";
                    pages.Add(new SlipPdfPage(path, role));
                }
            }

            if (pages.Count == 0 && string.IsNullOrWhiteSpace(pdf))
            {
                return false;
            }

            job = new SlipPdfPayload(fileId, pdf, pages);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private sealed record SlipPdfPayload(string FileId, string? PdfPath, IReadOnlyList<SlipPdfPage> Pages);
}

internal static class DrivePdfUpload
{
    public static async Task<string> SaveAsync(byte[] pdf, CancellationToken cancellationToken)
    {
        var token = Environment.GetEnvironmentVariable("DESKTOP_DRIVE_TOKEN");
        var folder = Environment.GetEnvironmentVariable("DESKTOP_DRIVE_FOLDER");
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(folder))
        {
            throw new InvalidOperationException("Set DESKTOP_DRIVE_TOKEN and DESKTOP_DRIVE_FOLDER, or put the Drive file id in the job payload. Do not commit a token.");
        }

        using var http = new HttpClient();
        using var content = new MultipartFormDataContent();
        var metadata = JsonSerializer.Serialize(new { name = "slip.pdf", parents = new[] { folder }, mimeType = "application/pdf" });
        content.Add(new StringContent(metadata, System.Text.Encoding.UTF8, "application/json"), "metadata");
        content.Add(new ByteArrayContent(pdf) { Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/pdf") } }, "file", "slip.pdf");
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://www.googleapis.com/upload/drive/v3/files?uploadType=multipart")
        {
            Content = content
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return document.RootElement.GetProperty("id").GetString() ?? throw new InvalidOperationException("Drive did not return a file id.");
    }
}
