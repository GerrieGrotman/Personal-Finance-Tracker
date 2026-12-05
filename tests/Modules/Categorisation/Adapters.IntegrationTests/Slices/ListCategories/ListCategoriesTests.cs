using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Adapters.Persistence;
using FinanceApp.Categorisation.Adapters.Slices.ListCategories;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.AddCategory;
using FinanceApp.Categorisation.Application.Slices.ListCategories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Categorisation.Adapters.IntegrationTests.Slices.ListCategories;

public sealed class ListCategoriesTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;

    public ListCategoriesTests()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddDbContext<CategorisationDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<ICatalogue, SqlCatalogue>();
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICommandHandler<AddCategoryCommand, AddCategoryResult>, AddCategoryCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListCategoriesQuery, IReadOnlyList<CategoryListItem>>, ListCategoriesQueryHandler>();
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<CategorisationDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task Categories_are_listed_by_name()
    {
        await using var scope = _services.CreateAsyncScope();
        var add = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddCategoryCommand, AddCategoryResult>>();
        await add.Handle(new AddCategoryCommand("Income"), CancellationToken.None);
        await add.Handle(new AddCategoryCommand("Groceries"), CancellationToken.None);
        var list = scope.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListCategoriesQuery, IReadOnlyList<CategoryListItem>>>();
        var rows = await list.Handle(ListCategoriesQuery.Instance, AccessScope.ForUser(new UserId(Guid.NewGuid()), false), CancellationToken.None);
        Assert.Equal(["Groceries", "Income"], rows.Select(row => row.Name).ToArray());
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
