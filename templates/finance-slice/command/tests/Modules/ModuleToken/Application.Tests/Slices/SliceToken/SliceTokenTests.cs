using FinanceApp.ModuleToken.Application.Slices.SliceToken;

namespace FinanceApp.ModuleToken.Application.Tests.Slices.SliceToken;

public class SliceTokenTests
{
    [Fact]
    public async Task SliceToken_is_not_implemented()
    {
        var handler = new SliceTokenCommandHandler();
        await handler.Handle(new SliceTokenCommand("example"), CancellationToken.None);
    }
}
