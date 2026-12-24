using Xunit;

namespace FinanceApp.ApplySql.Tests;

public class SqlScriptApplyTests
{
    [Fact]
    public void A_password_connection_string_is_refused()
    {
        Assert.False(SqlScriptApply.IsSafe("Server=example;Password=secret;"));
        Assert.False(SqlScriptApply.IsSafe(null));
        Assert.True(SqlScriptApply.IsSafe("Server=tcp:example.database.windows.net;Authentication=Active Directory Default;Encrypt=True;"));
    }

    [Fact]
    public void Device_code_replaces_the_default_sign_in()
    {
        Assert.True(SqlScriptApply.TryParse(["--auth", "devicecode"], out var directory, out var authentication, out var error));
        Assert.Null(directory);
        Assert.Null(error);
        Assert.Equal("Active Directory Device Code Flow", authentication);
        var connection = SqlScriptApply.WithAuthentication(
            "Server=tcp:example.database.windows.net;Authentication=Active Directory Default;Encrypt=True",
            authentication);
        Assert.Contains("Authentication=Active Directory Device Code Flow", connection, StringComparison.Ordinal);
        Assert.DoesNotContain("Active Directory Default", connection, StringComparison.Ordinal);
        Assert.True(SqlScriptApply.IsSafe(connection));
        Assert.True(SqlScriptApply.TryAuthentication("interactive", out var interactive));
        Assert.Equal("Active Directory Interactive", interactive);
        Assert.True(SqlScriptApply.TryParse(["--auth", "default"], out _, out var defaults, out _));
        Assert.Equal("Active Directory Default", defaults);
        Assert.False(SqlScriptApply.TryParse(["--auth", "password"], out _, out _, out var refused));
        Assert.Contains("devicecode", refused, StringComparison.Ordinal);
    }

    [Fact]
    public void Default_auth_sets_a_sixty_second_connect_timeout_and_retries_pause_errors()
    {
        var connection = SqlScriptApply.Prepare(
            "Server=tcp:example.database.windows.net;Database=ledger;Encrypt=True;Connect Timeout=15",
            "Active Directory Default");
        Assert.Contains("Authentication=Active Directory Default", connection, StringComparison.Ordinal);
        Assert.Contains("Connect Timeout=60", connection, StringComparison.Ordinal);
        Assert.DoesNotContain("Connect Timeout=15", connection, StringComparison.Ordinal);
        Assert.True(SqlScriptApply.IsTransient(new TimeoutException("The wait timed out.")));
        Assert.False(SqlScriptApply.IsTransient(new InvalidOperationException("A password is refused.")));
    }

    [Fact]
    public void Scripts_cover_each_module_and_the_outbox()
    {
        var root = FindRoot();
        var scripts = SqlScriptApply.List(Path.Combine(root, "infra", "sql"));
        var names = scripts.Select(script => script.Name).ToArray();
        Assert.Equal(
            ["001_ledger.sql", "002_categorisation.sql", "003_identity.sql", "004_documents.sql", "005_reporting.sql", "006_full_numbers.sql", "007_chart_and_allocations.sql", "008_slip_capture.sql", "009_slip_card_last4.sql", "010_slip_pdf_pages.sql", "011_slip_any_order.sql", "012_staff_payment_splits.sql", "013_optional_opening_balance.sql", "014_statement_documents.sql", "015_slip_references.sql", "016_rule_match_and_slip_lengths.sql"],
            names);
        var all = string.Join('\n', scripts.Select(script => script.Text));
        Assert.Contains("ledger.Outbox", all, StringComparison.Ordinal);
        Assert.Contains("categorisation.Outbox", all, StringComparison.Ordinal);
        Assert.Contains("[identity].AllowList", all, StringComparison.Ordinal);
        Assert.Contains("CREATE SCHEMA [identity]", all, StringComparison.Ordinal);
        Assert.Empty(ReservedSchemaWords.Unbracketed(all));
        Assert.Contains("CREATE SCHEMA documents", all, StringComparison.Ordinal);
        Assert.Contains("CREATE SCHEMA reporting", all, StringComparison.Ordinal);
        Assert.Contains("ledger.Allocations", all, StringComparison.Ordinal);
        Assert.Contains("Percentage", all, StringComparison.Ordinal);
        Assert.Contains("StaffPayment", all, StringComparison.Ordinal);
        Assert.Contains("documents.SlipLines", all, StringComparison.Ordinal);
        Assert.Contains("00000000-0000-0000-0000-0000000000a1", all, StringComparison.Ordinal);
        Assert.DoesNotContain("Password=", all, StringComparison.Ordinal);
        foreach (var script in scripts)
        {
            var batches = SqlScriptApply.Batches(script.Text);
            Assert.True(batches.Count >= 1);
            Assert.DoesNotContain("CREATE TABLE", batches[0], StringComparison.OrdinalIgnoreCase);
        }
    }

    private static string FindRoot()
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

        throw new InvalidOperationException("Repo root was not found.");
    }
}

public class ReservedSchemaWords
{
    public static readonly string[] Words = ["identity"];

    [Fact]
    public void An_unbracketed_identity_schema_is_rejected()
    {
        var found = Unbracketed("CREATE TABLE identity.AllowList (Id int);");
        Assert.Contains("identity", found, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Scripts_apply_on_sql_server_when_a_connection_is_configured()
    {
        var connectionString = Environment.GetEnvironmentVariable("SQL_SCRIPTS_CONNECTION");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            if (string.Equals(Environment.GetEnvironmentVariable("REQUIRE_SQL_SERVER"), "1", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("CI requires SQL_SCRIPTS_CONNECTION.");
            }

            return;
        }

        var scripts = SqlScriptApply.List(Path.Combine(FindRoot(), "infra", "sql"));
        await ApplyAsync(connectionString, scripts);
        await ApplyAsync(connectionString, scripts);
        await using var connection = new Microsoft.Data.SqlClient.SqlConnection(connectionString);
        await connection.OpenAsync();
        Assert.True(await ExistsAsync(connection, "[identity].AllowList"));
        Assert.True(await ExistsAsync(connection, "[identity].CategoryGrants"));
        Assert.True(await ExistsAsync(connection, "ledger.Outbox"));
        Assert.True(await ExistsAsync(connection, "categorisation.Outbox"));
    }

    public static IReadOnlyList<string> Unbracketed(string sql)
    {
        var code = Strip(sql);
        var found = new List<string>();
        foreach (var word in Words)
        {
            if (System.Text.RegularExpressions.Regex.IsMatch(code, $@"(?<!\[)\b{word}\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            {
                found.Add(word);
            }
        }

        return found;
    }

    private static async Task ApplyAsync(string connectionString, IReadOnlyList<SqlScript> scripts)
    {
        Microsoft.Data.SqlClient.SqlConnection? connection = null;
        for (var attempt = 0; attempt < 40; attempt++)
        {
            connection?.Dispose();
            connection = new Microsoft.Data.SqlClient.SqlConnection(connectionString);
            try
            {
                await connection.OpenAsync();
                break;
            }
            catch (Microsoft.Data.SqlClient.SqlException) when (attempt < 39)
            {
                await Task.Delay(TimeSpan.FromSeconds(3));
            }
        }

        await using var open = connection!;
        foreach (var script in scripts)
        {
            foreach (var batch in SqlScriptApply.Batches(script.Text))
            {
                await using var command = open.CreateCommand();
                command.CommandText = batch;
                await command.ExecuteNonQueryAsync();
            }
        }
    }

    private static async Task<bool> ExistsAsync(Microsoft.Data.SqlClient.SqlConnection connection, string name)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT OBJECT_ID(@name, N'U')";
        command.Parameters.AddWithValue("@name", name);
        return await command.ExecuteScalarAsync() is not null and not DBNull;
    }

    private static string FindRoot()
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

        throw new InvalidOperationException("Repo root was not found.");
    }

    private static string Strip(string sql)
    {
        var builder = new System.Text.StringBuilder(sql.Length);
        for (var i = 0; i < sql.Length; i++)
        {
            if (sql[i] == '-' && i + 1 < sql.Length && sql[i + 1] == '-')
            {
                while (i < sql.Length && sql[i] != '\n')
                {
                    i++;
                }

                builder.Append('\n');
                continue;
            }

            if (sql[i] == 'N' && i + 1 < sql.Length && sql[i + 1] == '\'')
            {
                i++;
            }

            if (sql[i] == '\'')
            {
                i++;
                while (i < sql.Length)
                {
                    if (sql[i] == '\'' && i + 1 < sql.Length && sql[i + 1] == '\'')
                    {
                        i += 2;
                        continue;
                    }

                    if (sql[i] == '\'')
                    {
                        break;
                    }

                    i++;
                }

                builder.Append(' ');
                continue;
            }

            builder.Append(sql[i]);
        }

        return builder.ToString();
    }
}
