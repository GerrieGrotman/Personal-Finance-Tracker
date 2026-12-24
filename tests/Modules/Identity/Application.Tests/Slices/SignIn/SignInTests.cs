using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Application.Slices.SignIn;
using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Tests.Slices.SignIn;

public class SignInTests
{
    [Fact]
    public async Task Signing_in_rejects_a_subject_that_is_not_on_the_allow_list()
    {
        var handler = new SignInCommandHandler(new AcceptingTokens("owner-subject"), new EmptyAllowList(), new NoBootstrap());
        var result = await handler.Handle(new SignInCommand("token"), CancellationToken.None);
        Assert.Equal(AccessErrors.NotAllowed, result.Error);
    }

    [Fact]
    public async Task Signing_in_returns_the_role_and_category_scope()
    {
        var entry = AllowListEntry.Add(new EntryId(Guid.NewGuid()), "owner-subject", "Owner").Value;
        var categoryId = Guid.NewGuid();
        entry.Grant(categoryId);
        var handler = new SignInCommandHandler(new AcceptingTokens("owner-subject"), new FixedAllowList(entry), new NoBootstrap());

        var result = await handler.Handle(new SignInCommand("token"), CancellationToken.None);

        Assert.Equal(entry.Id.Value, result.Value.UserId);
        Assert.Equal("Owner", result.Value.Role);
        Assert.Equal(categoryId, Assert.Single(result.Value.CategoryIds));
    }

    [Fact]
    public async Task An_empty_allow_list_can_admit_the_first_owner()
    {
        var entry = AllowListEntry.Add(new EntryId(Guid.NewGuid()), "owner-subject", "Owner").Value;
        var handler = new SignInCommandHandler(new AcceptingTokens("owner-subject"), new EmptyAllowList(), new Once(entry));
        var result = await handler.Handle(new SignInCommand("token"), CancellationToken.None);
        Assert.Equal("Owner", result.Value.Role);
        Assert.Equal(entry.Id.Value, result.Value.UserId);
    }

    private sealed class NoBootstrap : IFirstOwnerBootstrap
    {
        public Task<AllowListEntry?> TryAdmitAsync(string subject, CancellationToken cancellationToken) => Task.FromResult<AllowListEntry?>(null);
    }

    private sealed class Once(AllowListEntry entry) : IFirstOwnerBootstrap
    {
        public Task<AllowListEntry?> TryAdmitAsync(string subject, CancellationToken cancellationToken) => Task.FromResult<AllowListEntry?>(entry);
    }

    private sealed class AcceptingTokens(string subject) : IIdTokenValidator
    {
        public Task<string?> SubjectAsync(string token, CancellationToken cancellationToken) => Task.FromResult<string?>(subject);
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
