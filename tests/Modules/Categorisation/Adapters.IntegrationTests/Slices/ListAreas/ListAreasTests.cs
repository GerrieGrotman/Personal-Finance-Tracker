using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Adapters.Persistence;
using FinanceApp.Categorisation.Adapters.Slices.ListAreas;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.AddArea;
using FinanceApp.Categorisation.Application.Slices.ListAreas;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Categorisation.Adapters.IntegrationTests.Slices.ListAreas;

public sealed class ListAreasTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;

    public ListAreasTests()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddDbContext<CategorisationDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<ICatalogue, SqlCatalogue>();
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICommandHandler<AddAreaCommand, AddAreaResult>, AddAreaCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListAreasQuery, IReadOnlyList<AreaListItem>>, ListAreasQueryHandler>();
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<CategorisationDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task Areas_are_listed_by_name()
    {
        await using var scope = _services.CreateAsyncScope();
        var add = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddAreaCommand, AddAreaResult>>();
        await add.Handle(new AddAreaCommand("Town"), CancellationToken.None);
        await add.Handle(new AddAreaCommand("Online"), CancellationToken.None);
        var list = scope.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListAreasQuery, IReadOnlyList<AreaListItem>>>();
        var rows = await list.Handle(ListAreasQuery.Instance, AccessScope.ForUser(new UserId(Guid.NewGuid()), false), CancellationToken.None);
        Assert.Equal(["Online", "Town"], rows.Select(row => row.Name).ToArray());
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
