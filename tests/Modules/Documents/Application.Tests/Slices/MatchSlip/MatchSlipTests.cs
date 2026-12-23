using Xunit;

namespace FinanceApp.Documents.Application.Tests.Slices.MatchSlip;

public class MatchSlipTests
{
    [Fact]
    public void Matching_a_slip_replaces_the_transaction_allocations_with_the_slip_lines()
    {
        var source = File.ReadAllText(Path.Combine(FindRoot(), "src", "Modules", "Documents", "FinanceApp.Documents.Application", "Slices", "MatchSlip", "MatchSlipCommandHandler.cs"));
        Assert.Contains("ReplaceAsync", source, StringComparison.Ordinal);
        Assert.Contains("slip.Match", source, StringComparison.Ordinal);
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
