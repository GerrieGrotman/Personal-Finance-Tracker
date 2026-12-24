namespace FinanceApp.Documents.Contracts;

/// <summary>
/// Stores original statement bytes outside SQL (ADR-0015). Ledger import and download use this contract.
/// </summary>
public interface IStatementFileStore
{
    bool IsConfigured { get; }

    string Provider { get; }

    string NotConfiguredMessage { get; }

    Task<StoredStatementFile> SaveAsync(
        Stream content,
        string folder,
        string fileName,
        string contentType,
        CancellationToken cancellationToken);

    Task<StatementFileContent?> OpenAsync(string fileId, CancellationToken cancellationToken);
}

public sealed record StoredStatementFile(string Provider, string FileId, long Size);

public sealed record StatementFileContent(byte[] Bytes, string ContentType);
