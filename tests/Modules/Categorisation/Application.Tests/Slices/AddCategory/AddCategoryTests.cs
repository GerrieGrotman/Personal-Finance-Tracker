using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Tests.Slices.AddCategory;

public class AddCategoryTests
{
    [Fact]
    public void Creating_a_category_requires_a_name()
    {
        var category = Category.Create(new FinanceApp.BuildingBlocks.Domain.CategoryId(Guid.NewGuid()), "  ");
        Assert.Equal(CatalogueErrors.NameRequired, category.Error);
    }
}
