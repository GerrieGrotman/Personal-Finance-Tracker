using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Tests.Slices.MarkMixedSupplier;

public class MarkMixedSupplierTests
{
    [Fact]
    public void A_mixed_supplier_keeps_the_trimmed_token()
    {
        var supplier = MixedSupplier.Mark("  Hardware  ");
        Assert.Equal("Hardware", supplier.Value.Token);
    }
}
