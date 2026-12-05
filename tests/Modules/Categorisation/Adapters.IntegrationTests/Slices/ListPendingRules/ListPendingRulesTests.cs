using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Adapters.Persistence;
using FinanceApp.Categorisation.Adapters.Slices.ListPendingRules;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.ListPendingRules;
using FinanceApp.Categorisation.Application.Slices.ProposeRule;
using FinanceApp.Categorisation.Domain.Rules;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Categorisation.Adapters.IntegrationTests.Slices.ListPendingRules;

public sealed class ListPendingRulesTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;

    public ListPendingRulesTests()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddDbContext<CategorisationDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<ICatalogue, SqlCatalogue>();
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICommandHandler<ProposeRuleCommand, ProposeRuleResult>, ProposeRuleCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListPendingRulesQuery, IReadOnlyList<PendingRuleItem>>, ListPendingRulesQueryHandler>();
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<CategorisationDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task The_review_queue_lists_learned_rules_only()
    {
        await using var scope = _services.CreateAsyncScope();
        var propose = scope.ServiceProvider.GetRequiredService<ICommandHandler<ProposeRuleCommand, ProposeRuleResult>>();
        var categoryId = Guid.NewGuid();
        await propose.Handle(new ProposeRuleCommand("Grocer", categoryId, 1, "learned"), CancellationToken.None);
        await propose.Handle(new ProposeRuleCommand("Salary", categoryId, 1, "rule"), CancellationToken.None);
        var list = scope.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListPendingRulesQuery, IReadOnlyList<PendingRuleItem>>>();
        var rows = await list.Handle(ListPendingRulesQuery.Instance, AccessScope.ForUser(new FinanceApp.BuildingBlocks.Domain.UserId(Guid.NewGuid()), false), CancellationToken.None);
        Assert.Equal("Grocer", Assert.Single(rows).Token);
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
}
