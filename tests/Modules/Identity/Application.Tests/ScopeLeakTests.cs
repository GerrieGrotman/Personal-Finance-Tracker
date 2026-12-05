using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Identity.Adapters;
using FinanceApp.Identity.Adapters.Persistence;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Adapters.Slices.ListTransactions;
using FinanceApp.Ledger.Application.Slices.ListTransactions;
using FinanceApp.Ledger.Contracts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Identity.Application.Tests;

public sealed class ScopeLeakTests : IDisposable
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PartnerId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Groceries = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01");
    private static readonly Guid Income = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa02");
    private readonly SqliteConnection _ledger = new("Data Source=:memory:");
    private readonly SqliteConnection _identity = new("Data Source=:memory:");
    private readonly LedgerDbContext _ledgerDb;
    private readonly IdentityDbContext _identityDb;

    public ScopeLeakTests()
    {
        _ledger.Open();
        _identity.Open();
        _ledgerDb = new LedgerDbContext(new DbContextOptionsBuilder<LedgerDbContext>().UseSqlite(_ledger).Options);
        _identityDb = new IdentityDbContext(new DbContextOptionsBuilder<IdentityDbContext>().UseSqlite(_identity).Options);
        _ledgerDb.Database.EnsureCreated();
        _identityDb.Database.EnsureCreated();
        var accountId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        _ledgerDb.Accounts.Add(new AccountRow { Id = accountId, DisplayName = "Owner cheque", Institution = "Example Bank", Type = "Cheque", MaskedNumber = "****1001", OpeningBalance = 2000m, OpeningDate = new DateOnly(2026, 3, 1), OwnerId = OwnerId });
        _ledgerDb.Transactions.Add(new TransactionRow { Id = Guid.NewGuid(), AccountId = accountId, OwnerId = OwnerId, Date = new DateOnly(2026, 10, 1), TimeSource = "Statement", Description = "Corner Grocer", Amount = -20m, Balance = 1980m, Fingerprint = "g", CategoryId = Groceries });
        _ledgerDb.Transactions.Add(new TransactionRow { Id = Guid.NewGuid(), AccountId = accountId, OwnerId = OwnerId, Date = new DateOnly(2026, 10, 2), TimeSource = "Statement", Description = "Salary", Amount = 100m, Balance = 2080m, Fingerprint = "s", CategoryId = Income });
        _ledgerDb.AccountShares.Add(new AccountShareRow { AccountId = accountId, GranteeUserId = PartnerId, Level = 2 });
        _identityDb.Entries.Add(new EntryRow { Id = PartnerId, Subject = "partner-subject", Role = "Member", Grants = [new CategoryGrantRow { EntryId = PartnerId, CategoryId = Groceries }] });
        _ledgerDb.SaveChanges();
        _identityDb.SaveChanges();
    }

    [Fact]
    public async Task A_shared_account_shows_only_granted_categories_and_the_owner_flag_does_not_widen_it()
    {
        var partner = await ScopeFor(PartnerId, appOwner: false);
        var partnerRows = await List(partner);
        Assert.Equal("Corner Grocer", Assert.Single(partnerRows).Description);

        var flagged = await ScopeFor(PartnerId, appOwner: true);
        var flaggedRows = await List(flagged);
        Assert.Equal("Corner Grocer", Assert.Single(flaggedRows).Description);

        var stranger = await ScopeFor(Guid.Parse("33333333-3333-3333-3333-333333333333"), appOwner: true);
        Assert.Empty(await List(stranger));
    }

    private async Task<AccessScope> ScopeFor(Guid userId, bool appOwner)
    {
        var provider = new ComposedAccessScopeProvider(new MutableUser(userId, appOwner), new EfAccountAccessQueries(_ledgerDb), new SqlAllowList(_identityDb));
        return await provider.CurrentAsync(CancellationToken.None);
    }

    private Task<IReadOnlyList<Ledger.Contracts.Api.TransactionListItemDto>> List(AccessScope scope) =>
        new ListTransactionsQueryHandler(_ledgerDb).Handle(new ListTransactionsQuery(null, null, null, null), scope, CancellationToken.None);

    public void Dispose()
    {
        _ledgerDb.Dispose();
        _identityDb.Dispose();
        _ledger.Dispose();
        _identity.Dispose();
    }

    private sealed class MutableUser(Guid id, bool appOwner) : ICurrentUser
    {
        public UserId Id { get; } = new(id);
        public bool IsAppOwner { get; } = appOwner;
    }
}
