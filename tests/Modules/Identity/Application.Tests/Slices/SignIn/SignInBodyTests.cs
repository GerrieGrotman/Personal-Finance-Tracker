using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Identity.Adapters.Slices.SignIn;
using FinanceApp.Identity.Application.Slices.SignIn;
using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Tests.Slices.SignIn;

public class SignInBodyTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not-json")]
    [InlineData("{")]
    public async Task An_empty_or_unreadable_sign_in_body_is_a_bad_request(string? body)
    {
        var sender = new CountingSender();
        var endpoint = new SignInEndpoint(sender);
        var result = await endpoint.Handle(new EndpointRequest { Body = body }, CancellationToken.None);
        Assert.Equal(400, result.Status);
        Assert.Equal(0, sender.Calls);
    }

    [Fact]
    public async Task An_empty_json_object_is_still_rejected_as_sign_in()
    {
        var sender = new CountingSender();
        var endpoint = new SignInEndpoint(sender);
        var result = await endpoint.Handle(new EndpointRequest { Body = "{}" }, CancellationToken.None);
        Assert.Equal(401, result.Status);
        Assert.Equal(1, sender.Calls);
        Assert.Equal("", sender.Token);
    }

    private sealed class CountingSender : ISender
    {
        public int Calls { get; private set; }

        public string? Token { get; private set; }

        public Task<Result<TResult>> Send<TResult>(ICommand<TResult> command, CancellationToken cancellationToken)
        {
            Calls++;
            Token = command is SignInCommand signIn ? signIn.Token : null;
            return Task.FromResult(Result<TResult>.Fail(AccessErrors.NotAllowed));
        }

        public Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
