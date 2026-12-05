using FinanceApp.Identity.Adapters.Google;
using Microsoft.Extensions.Configuration;

namespace FinanceApp.Identity.Application.Tests;

public class GoogleIdTokenValidatorTests
{
    [Fact]
    public async Task A_token_is_rejected_when_no_client_id_is_configured()
    {
        var validator = new GoogleIdTokenValidator(new ConfigurationBuilder().Build());
        Assert.Null(await validator.SubjectAsync("a.b.c", CancellationToken.None));
    }

    [Fact]
    public async Task A_malformed_token_is_rejected_without_calling_google()
    {
        var validator = new GoogleIdTokenValidator(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:Google:ClientId"] = "test-client"
        }).Build());
        Assert.Null(await validator.SubjectAsync("not-a-jwt", CancellationToken.None));
    }
}
