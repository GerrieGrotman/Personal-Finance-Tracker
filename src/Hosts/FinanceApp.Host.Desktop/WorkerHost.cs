namespace FinanceApp.Host.Desktop;

public static class WorkerHost
{
    public static async Task<int> RunBatchAsync(ITray tray, CancellationToken cancellationToken)
    {
        var database = Environment.GetEnvironmentVariable("DESKTOP_DB") ?? "Data Source=desktop-jobs.db";
        var script = Environment.GetEnvironmentVariable("DESKTOP_PYTHON") ?? "";
        var api = Environment.GetEnvironmentVariable("DESKTOP_API") ?? "http://127.0.0.1:5080/api/";
        using var queue = new JobQueue(database);
        using var http = new HttpClient { BaseAddress = new Uri(api) };
        GoogleDesktopSignIn.Apply(http, await GoogleDesktopSignIn.ResolveAsync(cancellationToken));
        var worker = new JobWorker(queue, new PythonTool(script), new PythonTool(script), new HttpStatementPoster(http), new HttpSlipPoster(http), new HttpOutboxDrain(http), tray);
        return await worker.PumpAsync(DateTimeOffset.UtcNow, cancellationToken);
    }
}
