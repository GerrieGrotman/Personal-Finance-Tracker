using FinanceApp.Identity.Adapters.Google;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Domain.Access;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace FinanceApp.Identity.Application.Tests;

public class ApiAuthPolicyTests
{
    [Fact]
    public void Production_refuses_to_start_when_the_stub_is_enabled()
    {
        var configuration = Config(("Auth:Mode", "Stub"), ("Auth:Google:ClientId", "client"));
        var error = Assert.Throws<InvalidOperationException>(() => ApiAuthPolicy.EnsureSafe("Production", configuration));
        Assert.Contains("stub", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Production_refuses_to_start_when_the_client_id_is_missing()
    {
        var configuration = Config(("Auth:Mode", "Google"));
        Assert.Throws<InvalidOperationException>(() => ApiAuthPolicy.EnsureSafe("Production", configuration));
    }

    [Fact]
    public void Production_starts_when_google_and_a_client_id_are_set()
    {
        var configuration = Config(("Auth:Mode", "Google"), ("Auth:Google:ClientId", "client"));
        ApiAuthPolicy.EnsureSafe("Production", configuration);
    }

    [Fact]
    public void Development_may_use_the_stub()
    {
        ApiAuthPolicy.EnsureSafe("Development", Config(("Auth:Mode", "Stub")));
    }

    [Fact]
    public async Task The_stub_user_id_is_ignored_outside_development()
    {
        var entry = AllowListEntry.Add(new EntryId(Guid.NewGuid()), "owner-subject", "Owner").Value;
        var authenticator = new RequestAuthenticator(new NamedEnvironment("Production"), Config(("Auth:Mode", "Google"), ("Auth:Google:ClientId", "client")), new RejectingTokens(), new FixedAllowList(entry));
        var accepted = await authenticator.AuthenticateAsync(null, entry.Id.Value.ToString(), "true", CancellationToken.None);
        Assert.Null(accepted);
        Assert.False(authenticator.IsStub);
    }

    [Fact]
    public async Task Development_stub_accepts_the_sample_user_id()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var authenticator = new RequestAuthenticator(new NamedEnvironment("Development"), Config(("Auth:Mode", "Stub")), new RejectingTokens(), new EmptyAllowList());
        var accepted = await authenticator.AuthenticateAsync(null, id.ToString(), "true", CancellationToken.None);
        Assert.Equal(id, accepted!.UserId);
        Assert.True(accepted.IsAppOwner);
    }

    private static IConfiguration Config(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values.ToDictionary(pair => pair.Key, pair => pair.Value)).Build();

    private sealed class NamedEnvironment(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class RejectingTokens : IIdTokenValidator
    {
        public Task<string?> SubjectAsync(string token, CancellationToken cancellationToken) => Task.FromResult<string?>(null);
    }

    private sealed class EmptyAllowList : IAllowList
    {
        public Task AddAsync(AllowListEntry entry, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<AllowListEntry?> FindBySubjectAsync(string subject, CancellationToken cancellationToken) => Task.FromResult<AllowListEntry?>(null);
        public Task<AllowListEntry?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult<AllowListEntry?>(null);
        public Task<AllowListEntry?> FindOwnerAsync(CancellationToken cancellationToken) => Task.FromResult<AllowListEntry?>(null);
        public Task SaveAsync(AllowListEntry entry, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FixedAllowList(AllowListEntry entry) : IAllowList
    {
        public Task AddAsync(AllowListEntry added, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<AllowListEntry?> FindBySubjectAsync(string subject, CancellationToken cancellationToken) => Task.FromResult<AllowListEntry?>(entry);
        public Task<AllowListEntry?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult<AllowListEntry?>(entry);
        public Task<AllowListEntry?> FindOwnerAsync(CancellationToken cancellationToken) => Task.FromResult<AllowListEntry?>(entry.Role == "Owner" ? entry : null);
        public Task SaveAsync(AllowListEntry saved, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
