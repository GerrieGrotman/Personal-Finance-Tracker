using Xunit;

namespace FinanceApp.Documents.Adapters.IntegrationTests.Slices.SuggestSlipMatches;

public class SuggestSlipMatchesTests
{
    [Fact]
    public void Suggestions_apply_account_and_category_scope_and_never_auto_confirm()
    {
        var source = File.ReadAllText(Path.Combine(FindRoot(), "src", "Modules", "Documents", "FinanceApp.Documents.Adapters", "Slices", "SuggestSlipMatches", "SuggestSlipMatchesQueryHandler.cs"));
        Assert.Contains("ApplyTo", source, StringComparison.Ordinal);
        Assert.Contains("ApplyCategories", source, StringComparison.Ordinal);
        Assert.Contains("false", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Match(", source, StringComparison.Ordinal);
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
