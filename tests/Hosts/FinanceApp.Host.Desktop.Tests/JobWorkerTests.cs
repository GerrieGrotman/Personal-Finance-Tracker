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
        var worker = new JobWorker(queue, new EchoParser(), new EchoParser(), poster, drain, new ConsoleTray());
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

    private sealed class CountingDrain : IOutboxDrain
    {
        public int Calls { get; private set; }

        public Task DrainAsync(CancellationToken cancellationToken)
        {
            Calls++;
            return Task.CompletedTask;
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
