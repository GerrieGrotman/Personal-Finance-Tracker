using Xunit;

namespace FinanceApp.Documents.Application.Tests.Slices.AllocateSlipLine;

public class AllocateSlipLineTests
{
    [Fact]
    public void Allocating_a_line_proposes_an_item_rule_and_does_not_approve_it()
    {
        var source = File.ReadAllText(Path.Combine(FindRoot(), "src", "Modules", "Documents", "FinanceApp.Documents.Application", "Slices", "AllocateSlipLine", "AllocateSlipLineCommandHandler.cs"));
        Assert.Contains("ProposeItemRuleAsync", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Approve", source, StringComparison.Ordinal);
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
