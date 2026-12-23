using System.Diagnostics;

namespace FinanceApp.Host.Desktop;

public sealed class PythonTool(string scriptPath) : IStatementParser, ISlipOcr
{
    public Task<string> ParseAsync(string filePath, CancellationToken cancellationToken) => RunAsync(filePath, cancellationToken);

    public Task<string> ReadAsync(string filePath, CancellationToken cancellationToken) => RunAsync(filePath, cancellationToken);

    private async Task<string> RunAsync(string filePath, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(scriptPath))
        {
            throw new InvalidOperationException("Set Desktop:PythonScript to the external parser. The script is not in this repo.");
        }

        var start = new ProcessStartInfo("python3", $"\"{scriptPath}\" \"{filePath}\"")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Python did not start.");
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(await process.StandardError.ReadToEndAsync(cancellationToken));
        }

        return output;
    }
}

public sealed class HttpStatementPoster(HttpClient http) : IStatementPoster
{
    public async Task PostAsync(string idempotencyKey, string body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "statements")
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation("X-Idempotency-Key", idempotencyKey);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

public interface ISlipPoster
{
    Task PostAsync(string idempotencyKey, string body, CancellationToken cancellationToken);
}

public sealed class HttpSlipPoster(HttpClient http) : ISlipPoster
{
    public async Task PostAsync(string idempotencyKey, string body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "slips")
        {
            Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.TryAddWithoutValidation("X-Idempotency-Key", idempotencyKey);
        using var response = await http.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

public sealed class HttpOutboxDrain(HttpClient http) : IOutboxDrain
{
    public async Task DrainAsync(CancellationToken cancellationToken)
    {
        using var response = await http.PostAsync("system/outbox/drain", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"), cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

public sealed class ConsoleTray : ITray
{
    public string? Title { get; private set; }

    public void Show(string title) => Title = title;
}
