using Microsoft.Data.Sqlite;

namespace FinanceApp.Host.Desktop;

public sealed record ImportJob(long Id, string Kind, string Payload, string IdempotencyKey, int Attempts);

public sealed class JobQueue : IDisposable
{
    private readonly SqliteConnection _connection;

    public JobQueue(string connectionString)
    {
        _connection = new SqliteConnection(connectionString);
        _connection.Open();
        using var command = _connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Jobs (
                Id INTEGER PRIMARY KEY,
                Kind TEXT NOT NULL,
                Payload TEXT NOT NULL,
                IdempotencyKey TEXT NOT NULL UNIQUE,
                Attempts INTEGER NOT NULL,
                Status TEXT NOT NULL,
                NextAttemptUtc TEXT NOT NULL,
                LastError TEXT
            );
            """;
        command.ExecuteNonQuery();
    }

    public void Enqueue(string kind, string payload, string idempotencyKey, DateTimeOffset now)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = """
            INSERT OR IGNORE INTO Jobs (Kind, Payload, IdempotencyKey, Attempts, Status, NextAttemptUtc)
            VALUES ($kind, $payload, $key, 0, 'queued', $next);
            """;
        command.Parameters.AddWithValue("$kind", kind);
        command.Parameters.AddWithValue("$payload", payload);
        command.Parameters.AddWithValue("$key", idempotencyKey);
        command.Parameters.AddWithValue("$next", now.ToString("O"));
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<ImportJob> Due(DateTimeOffset now)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Kind, Payload, IdempotencyKey, Attempts
            FROM Jobs
            WHERE Status = 'queued' AND NextAttemptUtc <= $now
            ORDER BY Id;
            """;
        command.Parameters.AddWithValue("$now", now.ToString("O"));
        using var reader = command.ExecuteReader();
        var jobs = new List<ImportJob>();
        while (reader.Read())
        {
            jobs.Add(new ImportJob(reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetInt32(4)));
        }

        return jobs;
    }

    public void Complete(long id)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "UPDATE Jobs SET Status = 'completed', LastError = NULL WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public void Retry(long id, int attempts, DateTimeOffset next, string error)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = """
            UPDATE Jobs
            SET Attempts = $attempts, Status = $status, NextAttemptUtc = $next, LastError = $error
            WHERE Id = $id;
            """;
        command.Parameters.AddWithValue("$attempts", attempts);
        command.Parameters.AddWithValue("$status", attempts >= 5 ? "failed" : "queued");
        command.Parameters.AddWithValue("$next", next.ToString("O"));
        command.Parameters.AddWithValue("$error", error);
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public void Dispose() => _connection.Dispose();
}
