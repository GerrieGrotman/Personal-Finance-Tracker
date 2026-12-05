using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Adapters.Persistence;
using FinanceApp.Categorisation.Adapters.Slices.DryRunRule;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.DryRunRule;
using FinanceApp.Categorisation.Application.Slices.ProposeRule;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Categorisation.Adapters.IntegrationTests.Slices.DryRunRule;

public sealed class DryRunRuleTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;
    private readonly Guid _owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly Guid _account = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private readonly Guid _hiddenAccount = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private readonly Guid _groceries = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01");

    public DryRunRuleTests()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddDbContext<CategorisationDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<ICatalogue, SqlCatalogue>();
        services.AddSingleton<IIdGenerator>(_ => new GuidIdGenerator());
        services.AddSingleton<ILedgerQueries>(new FakeLedger(_owner, _account, _hiddenAccount, _groceries));
        services.AddScoped<ICommandHandler<ProposeRuleCommand, ProposeRuleResult>, ProposeRuleCommandHandler>();
        services.AddScoped<IScopedQueryHandler<DryRunRuleQuery, DryRunRuleResult>, DryRunRuleQueryHandler>();
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<CategorisationDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task A_dry_run_lists_visible_matches_and_does_not_approve_the_rule()
    {
        await using var scope = _services.CreateAsyncScope();
        var propose = scope.ServiceProvider.GetRequiredService<ICommandHandler<ProposeRuleCommand, ProposeRuleResult>>();
        var proposed = await propose.Handle(new ProposeRuleCommand("Grocer", _groceries, 1, "learned"), CancellationToken.None);
        var handler = scope.ServiceProvider.GetRequiredService<IScopedQueryHandler<DryRunRuleQuery, DryRunRuleResult>>();
        var scopeForUser = AccessScope.Create(
            new UserId(_owner),
            false,
            [Right.View],
            [],
            new Dictionary<Guid, AccountAccessLevel> { [_account] = AccountAccessLevel.Transactions });

        var preview = await handler.Handle(
            new DryRunRuleQuery(proposed.Value.RuleId, new DateOnly(2026, 3, 1), new DateOnly(2027, 2, 28)),
            scopeForUser,
            CancellationToken.None);

        Assert.Equal("Corner Grocer", Assert.Single(preview.Descriptions));
        Assert.Equal(1, preview.Version);
        var stored = await scope.ServiceProvider.GetRequiredService<CategorisationDbContext>().Rules.SingleAsync();
        Assert.Equal(4, stored.Source);
        Assert.False(stored.Superseded);
    }

    public void Dispose()
    {
        _services.Dispose();
        _connection.Dispose();
    }

    private sealed class GuidIdGenerator : IIdGenerator
    {
        public Guid NewGuid() => Guid.NewGuid();
    }

    private sealed class FakeLedger(Guid owner, Guid account, Guid hiddenAccount, Guid groceries) : ILedgerQueries
    {
        public Task<IReadOnlyList<TransactionExportRow>> ExportAsync(
            Guid userId,
            IReadOnlyDictionary<Guid, int> accountAccess,
            DateOnly from,
            DateOnly to,
            string? text,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<TransactionExportRow>>(
            [
                new(Guid.NewGuid(), account, owner, new DateOnly(2026, 10, 15), null, "Statement", "Corner Grocer", -80m, 1920m, null),
                new(Guid.NewGuid(), account, owner, new DateOnly(2026, 10, 16), null, "Statement", "Grocer market", -20m, 1900m, groceries),
                new(Guid.NewGuid(), hiddenAccount, Guid.Parse("22222222-2222-2222-2222-222222222222"), new DateOnly(2026, 10, 17), null, "Statement", "Hidden Grocer", -5m, 10m, null)
            ]);
    }
}
