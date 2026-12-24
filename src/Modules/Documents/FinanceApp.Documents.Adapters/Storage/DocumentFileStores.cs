using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Contracts;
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

    public bool IsConfigured =>
        string.Equals(configuration["Documents:FileStore"], "Drive", StringComparison.OrdinalIgnoreCase)
        && !string.IsNullOrWhiteSpace(configuration["Drive:FolderId"])
        && !string.IsNullOrWhiteSpace(configuration["Drive:AccessToken"]);

    public string NotConfiguredMessage =>
        "Google Drive is not configured. Set Documents:FileStore=Drive, Drive:FolderId and Drive:AccessToken. " +
        $"The OAuth scope is {DriveFileScope}. Do not commit a token.";

    public async Task<StoredFile> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken,
        string? folder = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        EnsureConfigured();
        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        var parent = await EnsureFolderAsync(folder, cancellationToken);
        var id = await UploadAsync(parent, SafeName(fileName), contentType, bytes, cancellationToken);
        return new StoredFile(Provider, id, bytes.LongLength, contentType);
    }

    public async Task<StoredFileContent?> OpenAsync(string fileId, CancellationToken cancellationToken)
    {
        EnsureConfigured();
        ArgumentException.ThrowIfNullOrWhiteSpace(fileId);
        using var http = Client();
        using var metaRequest = new HttpRequestMessage(
            HttpMethod.Get,
            "https://www.googleapis.com/drive/v3/files/" + Uri.EscapeDataString(fileId) + "?fields=mimeType");
        using var metaResponse = await http.SendAsync(metaRequest, cancellationToken);
        if (!metaResponse.IsSuccessStatusCode)
        {
            return null;
        }

        using var meta = JsonDocument.Parse(await metaResponse.Content.ReadAsStringAsync(cancellationToken));
        var contentType = meta.RootElement.TryGetProperty("mimeType", out var mime)
            ? mime.GetString() ?? "application/octet-stream"
            : "application/octet-stream";

        using var fileRequest = new HttpRequestMessage(
            HttpMethod.Get,
            "https://www.googleapis.com/drive/v3/files/" + Uri.EscapeDataString(fileId) + "?alt=media");
        using var fileResponse = await http.SendAsync(fileRequest, cancellationToken);
        if (!fileResponse.IsSuccessStatusCode)
        {
            return null;
        }

        var bytes = await fileResponse.Content.ReadAsByteArrayAsync(cancellationToken);
        return new StoredFileContent(bytes, contentType);
    }

    private void EnsureConfigured()
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException(NotConfiguredMessage);
        }
    }

    private HttpClient Client()
    {
        var http = new HttpClient();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", configuration["Drive:AccessToken"]);
        return http;
    }

    private async Task<string> EnsureFolderAsync(string? folder, CancellationToken cancellationToken)
    {
        var parent = configuration["Drive:FolderId"]!;
        if (string.IsNullOrWhiteSpace(folder))
        {
            return parent;
        }

        foreach (var part in folder.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            parent = await FindOrCreateFolderAsync(parent, SafeName(part), cancellationToken);
        }

        return parent;
    }

    private async Task<string> FindOrCreateFolderAsync(string parent, string name, CancellationToken cancellationToken)
    {
        using var http = Client();
        var query = Uri.EscapeDataString($"name = '{name.Replace("'", "\\'", StringComparison.Ordinal)}' and '{parent}' in parents and mimeType = 'application/vnd.google-apps.folder' and trashed = false");
        using var list = await http.GetAsync("https://www.googleapis.com/drive/v3/files?q=" + query + "&fields=files(id)", cancellationToken);
        list.EnsureSuccessStatusCode();
        using var found = JsonDocument.Parse(await list.Content.ReadAsStringAsync(cancellationToken));
        if (found.RootElement.TryGetProperty("files", out var files) && files.GetArrayLength() > 0)
        {
            return files[0].GetProperty("id").GetString() ?? parent;
        }

        using var create = new HttpRequestMessage(HttpMethod.Post, "https://www.googleapis.com/drive/v3/files")
        {
            Content = new StringContent(
                JsonSerializer.Serialize(new { name, mimeType = "application/vnd.google-apps.folder", parents = new[] { parent } }),
                Encoding.UTF8,
                "application/json")
        };
        using var created = await http.SendAsync(create, cancellationToken);
        created.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await created.Content.ReadAsStringAsync(cancellationToken));
        return body.RootElement.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("Drive did not return a folder id.");
    }

    private async Task<string> UploadAsync(string parent, string fileName, string contentType, byte[] bytes, CancellationToken cancellationToken)
    {
        using var http = Client();
        using var content = new MultipartFormDataContent();
        var metadata = JsonSerializer.Serialize(new { name = fileName, parents = new[] { parent }, mimeType = contentType });
        content.Add(new StringContent(metadata, Encoding.UTF8, "application/json"), "metadata");
        content.Add(new ByteArrayContent(bytes) { Headers = { ContentType = new MediaTypeHeaderValue(contentType) } }, "file", fileName);
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://www.googleapis.com/upload/drive/v3/files?uploadType=multipart")
        {
            Content = content
        };
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return document.RootElement.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("Drive did not return a file id.");
    }

    internal static string SafeName(string fileName)
    {
        var name = Path.GetFileName(fileName.Trim());
        return string.IsNullOrWhiteSpace(name) ? "statement.bin" : name;
    }
}

/// <summary>Local disk stand-in. Bytes stay under Documents:LocalPath so a restart can still download them.</summary>
internal sealed class LocalDocumentFileStore(IConfiguration configuration) : IDocumentFileStore
{
    public string Provider => "local";

    public bool IsConfigured => true;

    public string NotConfiguredMessage => "The local document store is ready.";

    public async Task<StoredFile> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken,
        string? folder = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        var relative = RelativePath(folder, fileName);
        var path = FullPath(relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = File.Create(path);
        await content.CopyToAsync(file, cancellationToken);
        await File.WriteAllTextAsync(path + ".type", contentType, cancellationToken);
        return new StoredFile(Provider, relative.Replace('\\', '/'), file.Length, contentType);
    }

    public async Task<StoredFileContent?> OpenAsync(string fileId, CancellationToken cancellationToken)
    {
        var path = FullPath(fileId);
        if (!File.Exists(path))
        {
            return null;
        }

        var bytes = await File.ReadAllBytesAsync(path, cancellationToken);
        var typePath = path + ".type";
        var contentType = File.Exists(typePath)
            ? (await File.ReadAllTextAsync(typePath, cancellationToken)).Trim()
            : "application/octet-stream";
        return new StoredFileContent(bytes, string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
    }

    private string Root =>
        string.IsNullOrWhiteSpace(configuration["Documents:LocalPath"])
            ? Path.Combine(Path.GetTempPath(), "finance-documents")
            : configuration["Documents:LocalPath"]!;

    private string FullPath(string fileId)
    {
        var relative = fileId.Replace('\\', '/').TrimStart('/');
        if (relative.Contains("..", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The file id is not a stored document path.");
        }

        return Path.GetFullPath(Path.Combine(Root, relative));
    }

    private static string RelativePath(string? folder, string fileName)
    {
        var name = DriveDocumentFileStore.SafeName(fileName);
        return string.IsNullOrWhiteSpace(folder) ? name : folder.Trim('/').Replace('\\', '/') + "/" + name;
    }
}

/// <summary>Test stand-in. It keeps the bytes in memory and returns a fake file id.</summary>
internal sealed class MemoryDocumentFileStore : IDocumentFileStore
{
    private readonly Dictionary<string, StoredFileContent> _files = new(StringComparer.Ordinal);

    public string Provider => "memory";

    public bool IsConfigured => true;

    public string NotConfiguredMessage => "The memory document store is ready.";

    public List<StoredFile> Saved { get; } = [];

    public async Task<StoredFile> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken,
        string? folder = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        await using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var id = "mem-" + Saved.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var stored = new StoredFile(Provider, id, buffer.Length, contentType);
        Saved.Add(stored);
        _files[id] = new StoredFileContent(buffer.ToArray(), contentType);
        _ = folder;
        return stored;
    }

    public Task<StoredFileContent?> OpenAsync(string fileId, CancellationToken cancellationToken) =>
        Task.FromResult(_files.TryGetValue(fileId, out var content) ? content : null);
}

internal sealed class StatementFileStore(IDocumentFileStore files) : IStatementFileStore
{
    public bool IsConfigured => files.IsConfigured;

    public string Provider => files.Provider;

    public string NotConfiguredMessage => files.NotConfiguredMessage;

    public async Task<StoredStatementFile> SaveAsync(
        Stream content,
        string folder,
        string fileName,
        string contentType,
        CancellationToken cancellationToken)
    {
        var stored = await files.SaveAsync(content, fileName, contentType, cancellationToken, folder);
        return new StoredStatementFile(stored.Provider, stored.FileId, stored.Size);
    }

    public async Task<StatementFileContent?> OpenAsync(string fileId, CancellationToken cancellationToken)
    {
        var opened = await files.OpenAsync(fileId, cancellationToken);
        return opened is null ? null : new StatementFileContent(opened.Bytes, opened.ContentType);
    }
}
