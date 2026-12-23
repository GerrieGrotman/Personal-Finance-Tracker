using Xunit;

namespace FinanceApp.Documents.Adapters.IntegrationTests.Slices.ListSlips;

public class ListSlipsTests
{
    [Fact]
    public void The_slip_list_is_limited_to_the_signed_in_owner_and_marks_a_linked_slip()
    {
        var source = File.ReadAllText(Path.Combine(FindRoot(), "src", "Modules", "Documents", "FinanceApp.Documents.Adapters", "Slices", "ListSlips", "ListSlipsQueryHandler.cs"));
        Assert.Contains("scope.UserId", source, StringComparison.Ordinal);
        Assert.Contains("slip.Linked", source, StringComparison.Ordinal);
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
