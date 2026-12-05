using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Tests.Slices.GrantCategory;

public class GrantCategoryTests
{
    [Fact]
    public void Granting_a_category_twice_keeps_one_id()
    {
        var entry = AllowListEntry.Add(new EntryId(Guid.NewGuid()), "family-subject", "Member").Value;
        var categoryId = Guid.NewGuid();
        entry.Grant(categoryId);
        entry.Grant(categoryId);
        Assert.Equal(categoryId, Assert.Single(entry.Categories));
    }
}
