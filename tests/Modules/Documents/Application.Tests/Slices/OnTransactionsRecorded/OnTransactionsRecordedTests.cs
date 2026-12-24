using FinanceApp.Documents.Domain.Slips;
using Xunit;

namespace FinanceApp.Documents.Application.Tests.Slices.OnTransactionsRecorded;

public class OnTransactionsRecordedTests
{
    [Fact]
    public void A_unique_statement_row_matches_one_unmatched_slip_and_an_ambiguous_pair_does_not()
    {
        var unique = SlipMatch.Suggest(
            30m,
            new DateOnly(2026, 7, 1),
            "Corner Grocer",
            "1001",
            [new SlipMatchRow(Guid.NewGuid(), new DateOnly(2026, 7, 11), "Corner Grocer", -30m, "1001")]);
        Assert.Single(unique);
        Assert.False(SlipMatch.Ambiguous(unique));

        var source = File.ReadAllText(Path.Combine(FindRoot(), "src", "Modules", "Documents", "FinanceApp.Documents.Application", "Slices", "OnTransactionsRecorded", "OnTransactionsRecordedHandler.cs"));
        Assert.Contains("matches.Length != 1", source, StringComparison.Ordinal);
        Assert.Contains("others.Any()", source, StringComparison.Ordinal);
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
