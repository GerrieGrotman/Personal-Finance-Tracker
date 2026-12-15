using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Identity.Adapters.Persistence;
using FinanceApp.Identity.Domain.Access;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace FinanceApp.Identity.Application.Tests;

public class FirstOwnerBootstrapTests
{
    [Fact]
    public async Task Bootstrap_admits_one_owner_and_then_stops()
    {
        await using var db = await OpenAsync();
        var configuration = Config(true);
        var bootstrap = new FirstOwnerBootstrap(db, configuration, new FixedIds(Guid.Parse("11111111-1111-1111-1111-111111111111")));

        var first = await bootstrap.TryAdmitAsync("owner-subject", CancellationToken.None);
        var second = await bootstrap.TryAdmitAsync("partner-subject", CancellationToken.None);

        Assert.NotNull(first);
        Assert.Equal("Owner", first.Role);
        Assert.Null(second);
        Assert.Equal(1, await db.Entries.CountAsync());
    }

    [Fact]
    public async Task Bootstrap_does_nothing_when_the_switch_is_off()
    {
        await using var db = await OpenAsync();
        var bootstrap = new FirstOwnerBootstrap(db, Config(false), new FixedIds(Guid.NewGuid()));
        Assert.Null(await bootstrap.TryAdmitAsync("owner-subject", CancellationToken.None));
        Assert.Equal(0, await db.Entries.CountAsync());
    }

    [Fact]
    public async Task A_subject_that_looks_like_an_address_is_not_stored()
    {
        await using var db = await OpenAsync();
        var bootstrap = new FirstOwnerBootstrap(db, Config(true), new FixedIds(Guid.NewGuid()));
        Assert.Null(await bootstrap.TryAdmitAsync("owner@example.com", CancellationToken.None));
        Assert.Equal(0, await db.Entries.CountAsync());
    }

    private static async Task<IdentityDbContext> OpenAsync()
    {
        var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<IdentityDbContext>().UseSqlite(connection).Options;
        var db = new IdentityDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return db;
    }

    private static IConfiguration Config(bool enabled) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:BootstrapOwner"] = enabled ? "true" : "false",
        }).Build();

    private sealed class FixedIds(Guid id) : IIdGenerator
    {
        public Guid NewGuid() => id;
    }
}
