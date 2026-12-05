using FinanceApp.BuildingBlocks.Application;
using FinanceApp.ModuleToken.Adapters.Slices.SliceToken;
using FinanceApp.ModuleToken.Application.Slices.SliceToken;

namespace FinanceApp.ModuleToken.Adapters.IntegrationTests.Slices.SliceToken;

public class SliceTokenTests
{
    [Fact]
    public async Task SliceToken_is_not_implemented()
    {
        var handler = new SliceTokenQueryHandler();
        await handler.Handle(new SliceTokenQuery(null), AccessScope.ForUser(default, false), CancellationToken.None);
    }
}
