using FinanceApp.Host.Desktop;
using Xunit;

namespace FinanceApp.Host.Desktop.Tests;

public sealed class JobWorkerTests : IDisposable
{
    private readonly string _database = Path.Combine(Path.GetTempPath(), "desktop-jobs-" + Guid.NewGuid().ToString("N") + ".db");

    [Fact]
    public async Task A_failed_post_stays_queued_and_a_repeat_of_the_same_key_does_not_post_twice()
    {
        var now = new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero);
        using var queue = new JobQueue("Data Source=" + _database);
        var poster = new FlakyPoster();
        var drain = new CountingDrain();
        var worker = new JobWorker(queue, new EchoParser(), new EchoParser(), poster, new SilentSlips(), drain, new ConsoleTray());
        queue.Enqueue("statement", "statement.json", "batch-1", now);
        queue.Enqueue("statement", "statement.json", "batch-1", now);

        Assert.Equal(0, await worker.PumpAsync(now, CancellationToken.None));
        Assert.Equal(1, poster.Calls);
        Assert.Equal(1, await worker.PumpAsync(now.AddMinutes(1), CancellationToken.None));
        Assert.Equal(2, poster.Calls);
        Assert.Equal(0, await worker.PumpAsync(now.AddMinutes(2), CancellationToken.None));
        Assert.Equal(2, poster.Calls);
        Assert.Equal(3, drain.Calls);
    }

    [Fact]
    public async Task The_desktop_client_sends_a_google_id_token_and_not_the_stub_user_header()
    {
        var handler = new RecordingHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("http://127.0.0.1:5080/api/") };
        GoogleDesktopSignIn.Apply(http, "header.payload.signature");
        using var response = await http.GetAsync("system/outbox/drain");
        Assert.Equal("Bearer", handler.Authorization?.Scheme);
        Assert.Equal("header.payload.signature", handler.Authorization?.Parameter);
        Assert.False(handler.HasUserHeader);
        var verifier = GoogleDesktopSignIn.Verifier();
        var challenge = GoogleDesktopSignIn.Challenge(verifier);
        Assert.NotEqual(verifier, challenge);
        var url = GoogleDesktopSignIn.AuthorizeUrl("client-id", GoogleDesktopSignIn.RedirectUri, challenge, "state-value");
        Assert.Contains("client_id=client-id", url, StringComparison.Ordinal);
        Assert.Contains("code_challenge_method=S256", url, StringComparison.Ordinal);
        Assert.DoesNotContain("client_secret", url, StringComparison.Ordinal);
        Assert.Equal("header.payload.signature", GoogleDesktopSignIn.IdTokenFromJson("{\"id_token\":\"header.payload.signature\"}"));
        using var body = GoogleDesktopSignIn.TokenRequest("client-id", GoogleDesktopSignIn.RedirectUri, "code", verifier, null);
        var form = await body.ReadAsStringAsync();
        Assert.Contains("code_verifier=", form, StringComparison.Ordinal);
        Assert.DoesNotContain("client_secret", form, StringComparison.Ordinal);
        Assert.True(response.IsSuccessStatusCode);
    }

    [Fact]
    public void Ocr_text_becomes_the_slip_capture_body_with_line_items()
    {
        var json = SlipCaptureJson.FromOcr(
            "drive-file",
            """
            Corner Grocer
            2026-12-01
            CARD ****1001
            milk 10.00
            coffee 12.00
            sugar 8.00
            VAT 0.00
            TOTAL 30.00
            """);
        using var document = System.Text.Json.JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal("drive-file", root.GetProperty("fileId").GetString());
        Assert.Equal("Corner Grocer", root.GetProperty("supplier").GetString());
        Assert.Equal(30.00m, root.GetProperty("total").GetDecimal());
        Assert.Equal("1001", root.GetProperty("cardLast4").GetString());
        Assert.Equal(3, root.GetProperty("lines").GetArrayLength());
        Assert.Equal("milk", root.GetProperty("lines")[0].GetProperty("text").GetString());
    }

    [Fact]
    public void Photos_and_a_card_machine_slip_become_one_pdf_with_marked_pages()
    {
        var jpeg = Convert.FromBase64String("/9j/4AAQSkZJRgABAgAAAQABAAD//gAQTGF2YzYwLjMxLjEwMgD/2wBDAAgEBAQEBAUFBQUFBQYGBgYGBgYGBgYGBgYHBwcICAgHBwcGBgcHCAgICAkJCQgICAgJCQoKCgwMCwsODg4RERT/xABMAAEBAAAAAAAAAAAAAAAAAAAABgEBAQAAAAAAAAAAAAAAAAAABgcQAQAAAAAAAAAAAAAAAAAAAAARAQAAAAAAAAAAAAAAAAAAAAD/wAARCAAIAAgDASIAAhEAAxEA/9oADAMBAAIRAxEAPwCLAFF/f//Z");
        var first = Path.Combine(Path.GetTempPath(), "slip-page-" + Guid.NewGuid().ToString("N") + ".jpg");
        var payment = Path.Combine(Path.GetTempPath(), "slip-pay-" + Guid.NewGuid().ToString("N") + ".jpg");
        File.WriteAllBytes(first, jpeg);
        File.WriteAllBytes(payment, jpeg);
        try
        {
            var pdf = SlipPdf.Assemble(
                [new SlipPdfPage(first, "purchase"), new SlipPdfPage(payment, "payment")],
                null);
            Assert.True(SlipPdf.IsPdf(pdf));
            Assert.Equal(2, SlipPdf.PageCount(pdf));
        }
        finally
        {
            File.Delete(first);
            File.Delete(payment);
        }
    }

    [Fact]
    public void Png_and_heic_photos_become_pages_of_the_slip_pdf()
    {
        var png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAgAAAAICAIAAABLbSncAAAACXBIWXMAAAABAAAAAQBPJcTWAAAAEElEQVR4nGNgYPiHAw0pCQCQsD+BbU3KfAAAAABJRU5ErkJggg==");
        var heic = Convert.FromBase64String("AAAAHGZ0eXBoZWljAAAAAG1pZjFoZWljbWlhZgAAAXxtZXRhAAAAAAAAACFoZGxyAAAAAAAAAABwaWN0AAAAAAAAAAAAAAAAAAAAACJpbG9jAAAAAERAAAEAAQAAAAABoAABAAAAAAAAADYAAAAjaWluZgAAAAAAAQAAABVpbmZlAgAAAAABAABodmMxAAAAAA5waXRtAAAAAAABAAAA/GlwcnAAAADcaXBjbwAAAHVodmNDAQNwAAAAkAAAAAAAHvAA/P34+AAADwNgAAEAGEABDAH//wNwAAADAJAAAAMAAAMAHroCQGEAAQApQgEBA3AAAAMAkAAAAwAAAwAeoCCBBZbqrprm4CGgwIAAAAyAAAADAIRiAAEABkQBwXPBiQAAABNjb2xybmNseAABAA0ABoAAAAAUaXNwZQAAAAAAAABAAAAAQAAAAChjbGFwAAAACAAAAAEAAAAIAAAAAf///8gAAAAC////yAAAAAIAAAAQcGl4aQAAAAADCAgIAAAAGGlwbWEAAAAAAAAAAQABBYECAwWEAAAAPm1kYXQAAAAyKAGvBPIWhzRxZNLf/jw//I/sh5//2iABJtUI7P1SxGAmv3XroGTEzROpbNAoK6inXqY=");
        var pngPath = Path.Combine(Path.GetTempPath(), "slip-page-" + Guid.NewGuid().ToString("N") + ".png");
        var heicPath = Path.Combine(Path.GetTempPath(), "slip-page-" + Guid.NewGuid().ToString("N") + ".heic");
        File.WriteAllBytes(pngPath, png);
        File.WriteAllBytes(heicPath, heic);
        try
        {
            Assert.True(SlipPhoto.IsPng(png));
            Assert.True(SlipPhoto.IsHeic(heic));
            Assert.True(SlipPhoto.IsJpeg(SlipPhoto.ToJpeg(pngPath)));
            Assert.True(SlipPhoto.IsJpeg(SlipPhoto.ToJpeg(heicPath)));
            var pdf = SlipPdf.Assemble(
                [new SlipPdfPage(pngPath, "purchase"), new SlipPdfPage(heicPath, "payment")],
                null);
            Assert.True(SlipPdf.IsPdf(pdf));
            Assert.Equal(2, SlipPdf.PageCount(pdf));
        }
        finally
        {
            File.Delete(pngPath);
            File.Delete(heicPath);
        }
    }

    [Fact]
    public void A_duplicate_payment_photo_does_not_add_another_pdf_page()
    {
        var jpeg = Convert.FromBase64String("/9j/4AAQSkZJRgABAgAAAQABAAD//gAQTGF2YzYwLjMxLjEwMgD/2wBDAAgEBAQEBAUFBQUFBQYGBgYGBgYGBgYGBgYHBwcICAgHBwcGBgcHCAgICAkJCQgICAgJCQoKCgwMCwsODg4RERT/xABMAAEBAAAAAAAAAAAAAAAAAAAABgEBAQAAAAAAAAAAAAAAAAAABgcQAQAAAAAAAAAAAAAAAAAAAAARAQAAAAAAAAAAAAAAAAAAAAD/wAARCAAIAAgDASIAAhEAAxEA/9oADAMBAAIRAxEAPwCLAFF/f//Z");
        var first = Path.Combine(Path.GetTempPath(), "slip-page-" + Guid.NewGuid().ToString("N") + ".jpg");
        File.WriteAllBytes(first, jpeg);
        try
        {
            var pdf = SlipPdf.Assemble([new SlipPdfPage(first, "payment")], null);
            var again = SlipPdf.Assemble([new SlipPdfPage(first, "payment")], pdf);
            Assert.Equal(SlipPdf.PageCount(pdf), SlipPdf.PageCount(again));
        }
        finally
        {
            File.Delete(first);
        }
    }

    [Fact]
    public void An_existing_pdf_is_kept_as_a_pdf()
    {
        var pdf = "%PDF-1.4\n1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n"u8.ToArray();
        var kept = SlipPdf.Assemble([], pdf);
        Assert.Equal(pdf, kept);
    }

    [Fact]
    public void Payment_page_ocr_confirms_the_card_and_does_not_add_line_items()
    {
        var json = SlipCaptureJson.FromOcr(
            "drive-pdf",
            """
            --- page 1 purchase ---
            Corner Grocer
            2026-12-01
            milk 10.00
            coffee 12.00
            sugar 8.00
            VAT 0.00
            TOTAL 30.00
            --- page 2 payment ---
            CARD ****1001
            AMOUNT 30.00
            """);
        using var document = System.Text.Json.JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(3, root.GetProperty("lines").GetArrayLength());
        Assert.Equal("1001", root.GetProperty("cardLast4").GetString());
        Assert.Equal(30.00m, root.GetProperty("paymentAmount").GetDecimal());
        Assert.Equal("payment", root.GetProperty("pages")[1].GetProperty("role").GetString());
    }

    [Fact]
    public void The_desktop_import_attaches_the_original_statement_file()
    {
        var path = Path.Combine(Path.GetTempPath(), "cheque-" + Guid.NewGuid().ToString("N") + ".pdf");
        File.WriteAllBytes(path, "%PDF-demo"u8.ToArray());
        try
        {
            var json = StatementFileAttach.WithOriginal(path, """{"accountId":"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa","transactions":[]}""");
            using var document = System.Text.Json.JsonDocument.Parse(json);
            Assert.Equal(Path.GetFileName(path), document.RootElement.GetProperty("fileName").GetString());
            Assert.Equal("application/pdf", document.RootElement.GetProperty("contentType").GetString());
            Assert.Equal(Convert.ToBase64String("%PDF-demo"u8.ToArray()), document.RootElement.GetProperty("contentBase64").GetString());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task The_python_adapter_refuses_to_run_without_a_script_path()
    {
        var tool = new PythonTool("");
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => tool.ParseAsync("statement.pdf", CancellationToken.None));
        Assert.Contains("not in this repo", error.Message, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        if (File.Exists(_database))
        {
            File.Delete(_database);
        }
    }

    private sealed class EchoParser : IStatementParser, ISlipOcr
    {
        public Task<string> ParseAsync(string filePath, CancellationToken cancellationToken) => Task.FromResult("{\"accountId\":\"aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa\",\"transactions\":[]}");

        public Task<string> ReadAsync(string filePath, CancellationToken cancellationToken) => Task.FromResult("slip");
    }

    private sealed class SilentSlips : ISlipPoster
    {
        public Task PostAsync(string idempotencyKey, string body, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class CountingDrain : IOutboxDrain
    {
        public int Calls { get; private set; }

        public Task DrainAsync(CancellationToken cancellationToken)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public System.Net.Http.Headers.AuthenticationHeaderValue? Authorization { get; private set; }

        public bool HasUserHeader { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Authorization = request.Headers.Authorization;
            HasUserHeader = request.Headers.Contains("X-User-Id");
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.NoContent));
        }
    }

    private sealed class FlakyPoster : IStatementPoster
    {
        public int Calls { get; private set; }

        public Task PostAsync(string idempotencyKey, string body, CancellationToken cancellationToken)
        {
            Calls++;
            if (Calls == 1)
            {
                throw new HttpRequestException("offline");
            }

            return Task.CompletedTask;
        }
    }
}
