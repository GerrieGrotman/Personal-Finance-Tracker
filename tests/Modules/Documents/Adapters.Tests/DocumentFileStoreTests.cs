using FinanceApp.Documents.Adapters.Storage;
using Microsoft.Extensions.Configuration;

namespace FinanceApp.Documents.Adapters.Tests;

public class DocumentFileStoreTests
{
    [Fact]
    public async Task Memory_store_returns_a_file_id_and_the_size()
    {
        var store = new MemoryDocumentFileStore();
        await using var body = new MemoryStream("fake-slip"u8.ToArray());

        var stored = await store.SaveAsync(body, "slip.jpg", "image/jpeg", CancellationToken.None);
        var opened = await store.OpenAsync(stored.FileId, CancellationToken.None);

        Assert.Equal("memory", stored.Provider);
        Assert.Equal(9, stored.Size);
        Assert.False(string.IsNullOrWhiteSpace(stored.FileId));
        Assert.NotNull(opened);
        Assert.Equal("fake-slip"u8.ToArray(), opened.Bytes);
        Assert.Equal("image/jpeg", opened.ContentType);
    }

    [Fact]
    public async Task Local_store_keeps_the_bytes_for_a_later_download()
    {
        var root = Path.Combine(Path.GetTempPath(), "finance-docs-" + Guid.NewGuid().ToString("N"));
        var store = new LocalDocumentFileStore(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Documents:LocalPath"] = root
        }).Build());
        await using var body = new MemoryStream("local-statement"u8.ToArray());

        var stored = await store.SaveAsync(body, "cheque.pdf", "application/pdf", CancellationToken.None, "statements/demo/2026");
        var opened = await store.OpenAsync(stored.FileId, CancellationToken.None);

        Assert.Equal("local", stored.Provider);
        Assert.NotNull(opened);
        Assert.Equal("local-statement"u8.ToArray(), opened.Bytes);
        Assert.Equal("application/pdf", opened.ContentType);
        Directory.Delete(root, recursive: true);
    }

    [Fact]
    public async Task Drive_store_refuses_to_run_without_configuration()
    {
        var store = new DriveDocumentFileStore(new ConfigurationBuilder().Build());
        await using var body = new MemoryStream([1, 2, 3]);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.SaveAsync(body, "slip.jpg", "image/jpeg", CancellationToken.None));

        Assert.Contains("drive.file", error.Message, StringComparison.Ordinal);
        Assert.Contains("Drive:AccessToken", error.Message, StringComparison.Ordinal);
        Assert.False(store.IsConfigured);
        Assert.Equal("google-drive", store.Provider);
    }
}
