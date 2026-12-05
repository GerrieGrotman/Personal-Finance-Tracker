using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Adapters.Persistence;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.AddCategory;
using FinanceApp.Categorisation.Application.Slices.ApproveRule;
using FinanceApp.Categorisation.Application.Slices.OnTransactionsRecorded;
using FinanceApp.Categorisation.Application.Slices.ProposeRule;
using FinanceApp.Ledger.Contracts.Events;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Categorisation.Application.Tests.Slices.OnTransactionsRecorded;

public sealed class OnTransactionsRecordedTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;

    public OnTransactionsRecordedTests()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddDbContext<CategorisationDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<ICatalogue, SqlCatalogue>();
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICommandHandler<AddCategoryCommand, AddCategoryResult>, AddCategoryCommandHandler>();
        services.AddScoped<ICommandHandler<ProposeRuleCommand, ProposeRuleResult>, ProposeRuleCommandHandler>();
        services.AddScoped<ICommandHandler<ApproveRuleCommand, ApproveRuleResult>, ApproveRuleCommandHandler>();
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<CategorisationDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task A_learned_rule_does_not_classify_until_it_is_approved_and_redelivery_is_a_no_op()
    {
        var categoryId = await AddCategoryAsync("Groceries");
        var ruleId = await ProposeAsync(categoryId, "learned");
        var transactionId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var integrationEvent = new TransactionsRecordedEvent(
            Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd"),
            DateTimeOffset.UnixEpoch,
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            [new RecordedTransaction(transactionId, Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), "Corner Grocer", -80m)]);

        await HandleAsync(integrationEvent);
        Assert.Equal(0, await CountClassificationsAsync());

        await ApproveAsync(ruleId);
        var again = integrationEvent with { EventId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee") };
        await HandleAsync(again);
        Assert.Equal(1, await CountClassificationsAsync());
        await HandleAsync(again);
        Assert.Equal(1, await CountClassificationsAsync());
    }

    private async Task<Guid> AddCategoryAsync(string name)
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddCategoryCommand, AddCategoryResult>>();
        return (await handler.Handle(new AddCategoryCommand(name), CancellationToken.None)).Value.CategoryId;
    }

    private async Task<Guid> ProposeAsync(Guid categoryId, string source)
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<ProposeRuleCommand, ProposeRuleResult>>();
        return (await handler.Handle(new ProposeRuleCommand("Grocer", categoryId, 10, source), CancellationToken.None)).Value.RuleId;
    }

    private async Task ApproveAsync(Guid ruleId)
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<ApproveRuleCommand, ApproveRuleResult>>();
        Assert.True((await handler.Handle(new ApproveRuleCommand(ruleId), CancellationToken.None)).IsSuccess);
    }

    private async Task HandleAsync(TransactionsRecordedEvent integrationEvent)
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = new OnTransactionsRecordedHandler(scope.ServiceProvider.GetRequiredService<ICatalogue>());
        await handler.Handle(integrationEvent, CancellationToken.None);
    }

    private async Task<int> CountClassificationsAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<CategorisationDbContext>().Classifications.CountAsync();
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
