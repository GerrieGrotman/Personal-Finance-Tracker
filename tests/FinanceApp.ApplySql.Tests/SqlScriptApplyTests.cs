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
    public void Scripts_cover_each_module_and_the_outbox()
    {
        var root = FindRoot();
        var scripts = SqlScriptApply.List(Path.Combine(root, "infra", "sql"));
        var names = scripts.Select(script => script.Name).ToArray();
        Assert.Equal(
            ["001_ledger.sql", "002_categorisation.sql", "003_identity.sql", "004_documents.sql", "005_reporting.sql"],
            names);
        var all = string.Join('\n', scripts.Select(script => script.Text));
        Assert.Contains("ledger.Outbox", all, StringComparison.Ordinal);
        Assert.Contains("categorisation.Outbox", all, StringComparison.Ordinal);
        Assert.Contains("identity.AllowList", all, StringComparison.Ordinal);
        Assert.Contains("CREATE SCHEMA documents", all, StringComparison.Ordinal);
        Assert.Contains("CREATE SCHEMA reporting", all, StringComparison.Ordinal);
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
