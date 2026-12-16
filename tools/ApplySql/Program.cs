using Microsoft.Data.SqlClient;

if (!SqlScriptApply.TryParse(args, out var directoryArg, out var authentication, out var error))
{
    Console.Error.WriteLine(error);
    return 1;
}

var connectionString = SqlScriptApply.WithAuthentication(Environment.GetEnvironmentVariable("SQL_CONNECTION"), authentication);
if (connectionString is null || !SqlScriptApply.IsSafe(connectionString))
{
    Console.Error.WriteLine("Set SQL_CONNECTION to an Azure AD connection string. A password is refused.");
    Console.Error.WriteLine("Sign-in is --auth default, --auth devicecode, or --auth interactive.");
    return 1;
}

var directory = directoryArg ?? Path.Combine(FindRoot(), "infra", "sql");
var scripts = SqlScriptApply.List(directory);
await using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();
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
        await using var command = connection.CreateCommand();
        command.CommandText = batch;
        await command.ExecuteNonQueryAsync();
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

    public static async Task EnsureVersionsAsync(SqlConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            IF OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NULL
            CREATE TABLE dbo.SchemaVersions (
                ScriptName NVARCHAR(200) NOT NULL CONSTRAINT PK_SchemaVersions PRIMARY KEY,
                AppliedUtc DATETIMEOFFSET NOT NULL
            );
            """;
        await command.ExecuteNonQueryAsync();
    }

    public static async Task<bool> AlreadyAppliedAsync(SqlConnection connection, string name)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM dbo.SchemaVersions WHERE ScriptName = @name";
        command.Parameters.AddWithValue("@name", name);
        var count = (int)(await command.ExecuteScalarAsync() ?? 0);
        return count > 0;
    }

    public static async Task MarkAppliedAsync(SqlConnection connection, string name)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "INSERT INTO dbo.SchemaVersions (ScriptName, AppliedUtc) VALUES (@name, SYSUTCDATETIME())";
        command.Parameters.AddWithValue("@name", name);
        await command.ExecuteNonQueryAsync();
    }
}

public sealed record SqlScript(string Name, string Text);
