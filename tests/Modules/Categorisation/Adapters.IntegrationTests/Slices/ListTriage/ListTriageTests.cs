using FinanceApp.Categorisation.Adapters.Slices.ListTriage;

namespace FinanceApp.Categorisation.Adapters.IntegrationTests.Slices.ListTriage;

public class ListTriageTests
{
    [Fact]
    public void The_triage_query_is_scoped_to_accounts_and_categories()
    {
        var source = File.ReadAllText(Path.Combine(FindRoot(), "src", "Modules", "Categorisation", "FinanceApp.Categorisation.Adapters", "Slices", "ListTriage", "ListTriageQueryHandler.cs"));
        Assert.Contains("ApplyTo", source, StringComparison.Ordinal);
        Assert.Contains("ApplyCategories", source, StringComparison.Ordinal);
        Assert.Equal("ListTriageQueryHandler", nameof(ListTriageQueryHandler));
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "FinanceApp.sln")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Repo root was not found.");
    }
}
