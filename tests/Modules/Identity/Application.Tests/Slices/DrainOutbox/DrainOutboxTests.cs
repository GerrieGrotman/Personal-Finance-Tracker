using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Application.Slices.DrainOutbox;
using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Tests.Slices.DrainOutbox;

public class DrainOutboxTests
{
    [Fact]
    public async Task The_owner_drains_every_module_and_a_member_is_refused()
    {
        var owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var partner = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var allow = new FakeAllowList(AllowListEntry.Restore(new EntryId(owner), "owner-subject", "Owner", []));
        var modules = new[] { new FakeModule(2), new FakeModule(1) };
        var ownerResult = await new DrainOutboxCommandHandler(allow, new FixedUser(owner), modules).Handle(DrainOutboxCommand.Instance, CancellationToken.None);
        var member = await new DrainOutboxCommandHandler(
            new FakeAllowList(AllowListEntry.Restore(new EntryId(partner), "partner-subject", "Member", [])),
            new FixedUser(partner),
            modules).Handle(DrainOutboxCommand.Instance, CancellationToken.None);

        Assert.Equal(3, ownerResult.Value.Drained);
        Assert.Equal(AccessErrors.NotOwner, member.Error);
    }

    private sealed class FakeModule(int count) : IModuleOutbox
    {
        public Task<int> DrainAsync(CancellationToken cancellationToken) => Task.FromResult(count);
    }

    private sealed class FixedUser(Guid id) : ICurrentUser
    {
        public UserId Id { get; } = new(id);
        public bool IsAppOwner => false;
    }

    private sealed class FakeAllowList(AllowListEntry entry) : IAllowList
    {
        public Task AddAsync(AllowListEntry item, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<AllowListEntry?> FindBySubjectAsync(string subject, CancellationToken cancellationToken) => Task.FromResult<AllowListEntry?>(entry);
        public Task<AllowListEntry?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<AllowListEntry?>(entry.Id.Value == userId ? entry : null);
        public Task<AllowListEntry?> FindOwnerAsync(CancellationToken cancellationToken) =>
            Task.FromResult<AllowListEntry?>(entry.Role == "Owner" ? entry : null);
        public Task SaveAsync(AllowListEntry item, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
