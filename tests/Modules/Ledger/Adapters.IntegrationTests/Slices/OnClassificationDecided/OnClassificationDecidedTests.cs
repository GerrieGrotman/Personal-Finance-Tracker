using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Adapters;
using FinanceApp.Categorisation.Adapters.Persistence;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.AddCategory;
using FinanceApp.Categorisation.Application.Slices.ProposeRule;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Categorisation.Contracts.Events;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.OnClassificationDecided;
using FinanceApp.Ledger.Contracts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters.IntegrationTests.Slices.OnClassificationDecided;

public sealed class OnClassificationDecidedTests : IDisposable
{
    private readonly SqliteConnection _ledger = new("Data Source=:memory:");
    private readonly SqliteConnection _categories = new("Data Source=:memory:");
    private readonly ServiceProvider _services;

    public OnClassificationDecidedTests()
    {
        _ledger.Open();
        _categories.Open();
        var services = new ServiceCollection();
        services.AddDbContext<LedgerDbContext>(options => options.UseSqlite(_ledger));
        services.AddDbContext<CategorisationDbContext>(options => options.UseSqlite(_categories));
        services.AddScoped<ITransactionRepository, SqlTransactionRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<OnClassificationDecidedHandler>();
        services.AddScoped<IClassificationDecidedHandler, ClassificationDecidedConsumer>();
        services.AddScoped<ICatalogue, SqlCatalogue>();
        services.AddSingleton<IClock, FixedClock>();
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICommandHandler<AddCategoryCommand, AddCategoryResult>, AddCategoryCommandHandler>();
        services.AddScoped<ICommandHandler<ProposeRuleCommand, ProposeRuleResult>, ProposeRuleCommandHandler>();
        services.AddScoped<ICategorisationApi, RulesCategorisationApi>();
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreated();
        scope.ServiceProvider.GetRequiredService<CategorisationDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task Classifying_a_transaction_writes_the_category_onto_the_ledger_row()
    {
        var transactionId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var accountId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        await using (var seed = _services.CreateAsyncScope())
        {
            var ledger = seed.ServiceProvider.GetRequiredService<LedgerDbContext>();
            ledger.Transactions.Add(new TransactionRow
            {
                Id = transactionId,
                AccountId = accountId,
                OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Date = new DateOnly(2026, 10, 15),
                TimeSource = "Statement",
                Description = "Corner Grocer",
                Amount = -80m,
                Balance = 1920m,
                Fingerprint = "g"
            });
            await ledger.SaveChangesAsync();
            var categories = seed.ServiceProvider.GetRequiredService<ICommandHandler<AddCategoryCommand, AddCategoryResult>>();
            var categoryId = (await categories.Handle(new AddCategoryCommand("Groceries"), CancellationToken.None)).Value.CategoryId;
            var rules = seed.ServiceProvider.GetRequiredService<ICommandHandler<ProposeRuleCommand, ProposeRuleResult>>();
            await rules.Handle(new ProposeRuleCommand("Grocer", categoryId, 10, "rule"), CancellationToken.None);
        }

        await using (var run = _services.CreateAsyncScope())
        {
            var api = run.ServiceProvider.GetRequiredService<ICategorisationApi>();
            await api.ClassifyAsync([new TransactionToClassify(transactionId, accountId, "Corner Grocer", -80m)], CancellationToken.None);
            await api.ClassifyAsync([new TransactionToClassify(transactionId, accountId, "Corner Grocer", -80m)], CancellationToken.None);
        }

        await using var check = _services.CreateAsyncScope();
        var row = await check.ServiceProvider.GetRequiredService<LedgerDbContext>().Transactions.SingleAsync();
        Assert.NotNull(row.CategoryId);
    }

    public void Dispose()
    {
        _services.Dispose();
        _ledger.Dispose();
        _categories.Dispose();
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
    }

    private sealed class GuidIdGenerator : IIdGenerator
    {
        public Guid NewGuid() => Guid.NewGuid();
    }
}
