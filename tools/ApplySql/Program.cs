using Microsoft.Data.SqlClient;

if (!SqlScriptApply.TryParse(args, out var directoryArg, out var authentication, out var error))
{
    Console.Error.WriteLine(error);
    return 1;
}

var connectionString = SqlScriptApply.Prepare(Environment.GetEnvironmentVariable("SQL_CONNECTION"), authentication);
if (connectionString is null || !SqlScriptApply.IsSafe(connectionString))
{
    Console.Error.WriteLine("Set SQL_CONNECTION to an Azure AD connection string. A password is refused.");
    Console.Error.WriteLine("Sign-in is --auth default, --auth devicecode, or --auth interactive.");
    return 1;
}

var directory = directoryArg ?? Path.Combine(FindRoot(), "infra", "sql");
var scripts = SqlScriptApply.List(directory);
await using var connection = await SqlScriptApply.OpenAsync(connectionString);
await SqlScriptApply.EnsureVersionsAsync(connection);
foreach (var script in scripts)
{
    if (await SqlScriptApply.AlreadyAppliedAsync(connection, script.Name))
    {
        Console.WriteLine($"Skip {script.Name}");
        continue;
    }

    Console.WriteLine($"Apply {script.Name}");
    foreach (var batch in SqlScriptApply.Batches(script.Text))
    {
        await SqlScriptApply.ExecuteAsync(connection, batch);
    }

    await SqlScriptApply.MarkAppliedAsync(connection, script.Name);
}

Console.WriteLine($"Applied {scripts.Count} scripts.");
return 0;

static string FindRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir is not null)
    {
        if (Directory.Exists(Path.Combine(dir.FullName, "infra", "sql")))
        {
            return dir.FullName;
        }

        dir = dir.Parent;
    }

    return Directory.GetCurrentDirectory();
}

public static class SqlScriptApply
{
    public static bool TryParse(string[] args, out string? directory, out string authentication, out string? error)
    {
        directory = null;
        authentication = "Active Directory Default";
        error = null;
        for (var index = 0; index < args.Length; index++)
        {
            if (string.Equals(args[index], "--auth", StringComparison.OrdinalIgnoreCase))
            {
                if (index + 1 >= args.Length || !TryAuthentication(args[++index], out authentication))
                {
                    error = "Use --auth devicecode, --auth interactive, or --auth default.";
                    return false;
                }

                continue;
            }

            if (args[index].StartsWith('-'))
            {
                error = "Unknown option " + args[index] + ".";
                return false;
            }

            directory = args[index];
        }

        return true;
    }

    public static bool TryAuthentication(string name, out string authentication)
    {
        switch (name.Trim().ToLowerInvariant())
        {
            case "devicecode":
            case "device-code":
                authentication = "Active Directory Device Code Flow";
                return true;
            case "interactive":
                authentication = "Active Directory Interactive";
                return true;
            case "default":
                authentication = "Active Directory Default";
                return true;
            default:
                authentication = "";
                return false;
        }
    }

    public const int ConnectTimeoutSeconds = 60;
    public const int RetryCount = 12;

    public static string? WithAuthentication(string? connectionString, string authentication)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString;
        }

        var parts = connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(part => !part.StartsWith("Authentication=", StringComparison.OrdinalIgnoreCase));
        return string.Join(';', parts.Append("Authentication=" + authentication));
    }

    public static string? Prepare(string? connectionString, string authentication)
    {
        var authenticated = WithAuthentication(connectionString, authentication);
        if (string.IsNullOrWhiteSpace(authenticated))
        {
            return authenticated;
        }

        var parts = authenticated.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(part =>
                !part.StartsWith("Connect Timeout=", StringComparison.OrdinalIgnoreCase)
                && !part.StartsWith("Connection Timeout=", StringComparison.OrdinalIgnoreCase));
        return string.Join(';', parts.Append("Connect Timeout=" + ConnectTimeoutSeconds));
    }

    public static bool IsTransient(Exception error)
    {
        if (error is TimeoutException)
        {
            return true;
        }

        if (error is not SqlException sql)
        {
            return error.InnerException is not null && IsTransient(error.InnerException);
        }

        if (sql.Number is 40613 or -2 or 4060 or 40197 or 40501 or 40615 or 49918 or 49919 or 49920 or 10928 or 10929)
        {
            return true;
        }

        return sql.Message.Contains("timeout", StringComparison.OrdinalIgnoreCase)
            || sql.Message.Contains("paused", StringComparison.OrdinalIgnoreCase)
            || sql.Message.Contains("not currently available", StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<SqlConnection> OpenAsync(string connectionString)
    {
        Exception? last = null;
        for (var attempt = 1; attempt <= RetryCount; attempt++)
        {
            var connection = new SqlConnection(connectionString);
            try
            {
                await connection.OpenAsync();
                return connection;
            }
            catch (Exception ex) when (IsTransient(ex) && attempt < RetryCount)
            {
                last = ex;
                await connection.DisposeAsync();
                Console.WriteLine($"SQL is waking up. Retry {attempt} of {RetryCount}.");
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(5 * attempt, 15)));
            }
            catch
            {
                await connection.DisposeAsync();
                throw;
            }
        }

        throw last ?? new TimeoutException("SQL did not accept a connection.");
    }

    public static async Task ExecuteAsync(SqlConnection connection, string batch)
    {
        Exception? last = null;
        for (var attempt = 1; attempt <= RetryCount; attempt++)
        {
            try
            {
                if (connection.State != System.Data.ConnectionState.Open)
                {
                    await connection.OpenAsync();
                }

                await using var command = connection.CreateCommand();
                command.CommandTimeout = ConnectTimeoutSeconds;
                command.CommandText = batch;
                await command.ExecuteNonQueryAsync();
                return;
            }
            catch (Exception ex) when (IsTransient(ex) && attempt < RetryCount)
            {
                last = ex;
                Console.WriteLine($"SQL command retry {attempt} of {RetryCount}.");
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(5 * attempt, 15)));
            }
        }

        throw last ?? new TimeoutException("SQL did not run the command.");
    }

    public static bool IsSafe(string? connectionString) =>
        !string.IsNullOrWhiteSpace(connectionString)
        && connectionString.Contains("Authentication=Active Directory", StringComparison.OrdinalIgnoreCase)
        && !connectionString.Contains("Password=", StringComparison.OrdinalIgnoreCase);

    public static IReadOnlyList<string> Batches(string text) =>
        System.Text.RegularExpressions.Regex.Split(text, @"^\s*GO\s*$", System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            .Select(batch => batch.Trim())
            .Where(batch => batch.Length > 0)
            .ToArray();

    public static IReadOnlyList<SqlScript> List(string directory) =>
        Directory.GetFiles(directory, "*.sql")
            .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
            .Select(path => new SqlScript(Path.GetFileName(path), File.ReadAllText(path)))
            .ToArray();

    public static Task EnsureVersionsAsync(SqlConnection connection) =>
        ExecuteAsync(connection, """
            IF OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NULL
            CREATE TABLE dbo.SchemaVersions (
                ScriptName NVARCHAR(200) NOT NULL CONSTRAINT PK_SchemaVersions PRIMARY KEY,
                AppliedUtc DATETIMEOFFSET NOT NULL
            );
            """);

    public static async Task<bool> AlreadyAppliedAsync(SqlConnection connection, string name)
    {
        Exception? last = null;
        for (var attempt = 1; attempt <= RetryCount; attempt++)
        {
            try
            {
                if (connection.State != System.Data.ConnectionState.Open)
                {
                    await connection.OpenAsync();
                }

                await using var command = connection.CreateCommand();
                command.CommandTimeout = ConnectTimeoutSeconds;
                command.CommandText = "SELECT COUNT(1) FROM dbo.SchemaVersions WHERE ScriptName = @name";
                command.Parameters.AddWithValue("@name", name);
                var count = (int)(await command.ExecuteScalarAsync() ?? 0);
                return count > 0;
            }
            catch (Exception ex) when (IsTransient(ex) && attempt < RetryCount)
            {
                last = ex;
                Console.WriteLine($"SQL command retry {attempt} of {RetryCount}.");
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(5 * attempt, 15)));
            }
        }

        throw last ?? new TimeoutException("SQL did not read schema versions.");
    }

    public static async Task MarkAppliedAsync(SqlConnection connection, string name)
    {
        Exception? last = null;
        for (var attempt = 1; attempt <= RetryCount; attempt++)
        {
            try
            {
                if (connection.State != System.Data.ConnectionState.Open)
                {
                    await connection.OpenAsync();
                }

                await using var command = connection.CreateCommand();
                command.CommandTimeout = ConnectTimeoutSeconds;
                command.CommandText = """
                    IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE ScriptName = @name)
                    INSERT INTO dbo.SchemaVersions (ScriptName, AppliedUtc) VALUES (@name, SYSUTCDATETIME());
                    """;
                command.Parameters.AddWithValue("@name", name);
                await command.ExecuteNonQueryAsync();
                return;
            }
            catch (Exception ex) when (IsTransient(ex) && attempt < RetryCount)
            {
                last = ex;
                Console.WriteLine($"SQL command retry {attempt} of {RetryCount}.");
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(5 * attempt, 15)));
            }
        }

        throw last ?? new TimeoutException("SQL did not record the applied script.");
    }
}

public sealed record SqlScript(string Name, string Text);
