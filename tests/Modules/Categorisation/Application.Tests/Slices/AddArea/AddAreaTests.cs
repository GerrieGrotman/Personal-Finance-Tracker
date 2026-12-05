using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Tests.Slices.AddArea;

public class AddAreaTests
{
    [Fact]
    public void Creating_an_area_keeps_the_trimmed_name()
    {
        var area = Area.Create(new AreaId(Guid.NewGuid()), "  Online  ");
        Assert.Equal("Online", area.Value.Name);
    }
}
