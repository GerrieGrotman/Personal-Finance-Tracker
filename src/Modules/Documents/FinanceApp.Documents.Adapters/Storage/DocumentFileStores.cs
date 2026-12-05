using FinanceApp.Documents.Application.Ports;
using Microsoft.Extensions.Configuration;

namespace FinanceApp.Documents.Adapters.Storage;

/// <summary>
/// Google Drive adapter. Uses an app folder and returns the Drive file id.
/// OAuth scope is drive.file. Tokens are not read from the repo.
/// </summary>
internal sealed class DriveDocumentFileStore(IConfiguration configuration) : IDocumentFileStore
{
    public const string DriveFileScope = "https://www.googleapis.com/auth/drive.file";

    public string Provider => "google-drive";

    public Task<StoredFile> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        var folder = configuration["Drive:FolderId"];
        var configured = string.Equals(configuration["Documents:FileStore"], "Drive", StringComparison.OrdinalIgnoreCase);
        if (!configured || string.IsNullOrWhiteSpace(folder))
        {
            throw new InvalidOperationException(
                "Google Drive is not configured. Set Documents:FileStore=Drive and Drive:FolderId. " +
                $"The OAuth scope is {DriveFileScope}. Do not commit a token.");
        }

        throw new InvalidOperationException(
            "Drive upload is not called from this process in phase 1. The client uploads to the app folder and the API stores the file id (ADR-0012, ADR-0015).");
    }
}

/// <summary>Test and local stand-in. It keeps the bytes in memory and returns a fake file id.</summary>
internal sealed class MemoryDocumentFileStore : IDocumentFileStore
{
    public string Provider => "memory";

    public List<StoredFile> Saved { get; } = [];

    public async Task<StoredFile> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var stored = new StoredFile(Provider, "mem-" + Saved.Count.ToString(System.Globalization.CultureInfo.InvariantCulture), buffer.Length);
        Saved.Add(stored);
        return stored;
    }
}
