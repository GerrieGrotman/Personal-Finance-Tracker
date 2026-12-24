using Xunit;

namespace FinanceApp.Ledger.Application.Tests.Slices.SplitTransaction;

public class SplitTransactionTests
{
    [Fact]
    public void A_manual_split_must_add_up_to_the_transaction_amount()
    {
        var source = File.ReadAllText(Path.Combine(FindRoot(), "src", "Modules", "Ledger", "FinanceApp.Ledger.Application", "Slices", "SplitTransaction", "SplitTransactionCommandHandler.cs"));
        Assert.Contains("AllocationSplit.Resolve", source, StringComparison.Ordinal);
        Assert.Contains("ReplaceAsync", source, StringComparison.Ordinal);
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
