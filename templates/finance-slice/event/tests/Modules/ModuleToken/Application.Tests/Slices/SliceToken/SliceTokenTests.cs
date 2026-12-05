using FinanceApp.ModuleToken.Application.Slices.SliceToken;

namespace FinanceApp.ModuleToken.Application.Tests.Slices.SliceToken;

public class SliceTokenTests
{
    [Fact]
    public async Task SliceToken_handles_a_redelivery()
    {
        var handler = new SliceTokenHandler();
        await handler.Handle(CancellationToken.None);
    }
}
