namespace FinanceApp.Documents.Application.Ports;

/// <summary>
/// Provider-neutral store for original document bytes (ADR-0015).
/// Drive is the current adapter. Blob or OneDrive would be another adapter.
/// </summary>
internal interface IDocumentFileStore
{
    string Provider { get; }

    bool IsConfigured { get; }

    string NotConfiguredMessage { get; }

    Task<StoredFile> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken,
        string? folder = null);

    Task<StoredFileContent?> OpenAsync(string fileId, CancellationToken cancellationToken);
}

internal sealed record StoredFile(string Provider, string FileId, long Size, string ContentType);

internal sealed record StoredFileContent(byte[] Bytes, string ContentType);
