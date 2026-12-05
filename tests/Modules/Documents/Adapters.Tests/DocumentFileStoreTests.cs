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

        Assert.Equal("memory", stored.Provider);
        Assert.Equal(9, stored.Size);
        Assert.False(string.IsNullOrWhiteSpace(stored.FileId));
    }

    [Fact]
    public async Task Drive_store_refuses_to_run_without_configuration()
    {
        var store = new DriveDocumentFileStore(new ConfigurationBuilder().Build());
        await using var body = new MemoryStream([1, 2, 3]);

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            store.SaveAsync(body, "slip.jpg", "image/jpeg", CancellationToken.None));

        Assert.Contains("drive.file", error.Message, StringComparison.Ordinal);
        Assert.Equal("google-drive", store.Provider);
    }
}
