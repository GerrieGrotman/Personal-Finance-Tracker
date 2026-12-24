using FinanceApp.Documents.Contracts;

namespace FinanceApp.Ledger.Adapters.IntegrationTests;

internal sealed class MemoryStatementFileStore : IStatementFileStore
{
    private readonly Dictionary<string, StatementFileContent> _files = new(StringComparer.Ordinal);
    private int _next;

    public bool IsConfigured { get; set; } = true;

    public string Provider => "memory";

    public string NotConfiguredMessage =>
        "Google Drive is not configured. Set Documents:FileStore=Drive, Drive:FolderId and Drive:AccessToken. The file was not stored.";

    public int Saves { get; private set; }

    public Task<StoredStatementFile> SaveAsync(Stream content, string folder, string fileName, string contentType, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException(NotConfiguredMessage);
        }

        using var buffer = new MemoryStream();
        content.CopyTo(buffer);
        var id = "mem-" + _next.ToString(System.Globalization.CultureInfo.InvariantCulture);
        _next++;
        Saves++;
        _files[id] = new StatementFileContent(buffer.ToArray(), contentType);
        _ = folder;
        _ = fileName;
        return Task.FromResult(new StoredStatementFile(Provider, id, buffer.Length));
    }

    public Task<StatementFileContent?> OpenAsync(string fileId, CancellationToken cancellationToken) =>
        Task.FromResult(_files.TryGetValue(fileId, out var content) ? content : null);
}
