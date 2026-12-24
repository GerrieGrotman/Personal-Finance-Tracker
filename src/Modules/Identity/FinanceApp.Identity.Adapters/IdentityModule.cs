using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Identity.Adapters.Google;
using FinanceApp.Identity.Adapters.Persistence;
using FinanceApp.Identity.Adapters.Slices.AddAllowListEntry;
using FinanceApp.Identity.Adapters.Slices.DrainOutbox;
using FinanceApp.Identity.Adapters.Slices.GrantCategory;
using FinanceApp.Identity.Adapters.Slices.SignIn;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Contracts;
using FinanceApp.Identity.Application.Slices.AddAllowListEntry;
using FinanceApp.Identity.Application.Slices.DrainOutbox;
using FinanceApp.Identity.Application.Slices.GrantCategory;
using FinanceApp.Identity.Application.Slices.SignIn;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Identity.Adapters;

public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        var connectionString = configuration.GetConnectionString("Identity") ?? "Data Source=finance-identity.db";
        if (connectionString.Contains("Password=", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Refusing an Identity connection string that contains a password.");
        }

        services.AddDbContext<IdentityDbContext>(options =>
        {
            if (connectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
                && !connectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseSqlServer(SqlServerConnection.Prepare(connectionString), sql =>
                {
                    // The free Azure SQL database pauses when idle and takes up to about a minute to resume.
                    // -2 is the client timeout, including "Connection Timeout Expired ... post-login phase" while it resumes.
                    // EF Core does not retry -2 unless it is listed here.
                    sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: [-2, 40613]);
                    sql.CommandTimeout(60);
                });
            }
        });

        services.AddScoped<IAllowList, SqlAllowList>();
        services.AddScoped<IHouseholdOwner, HouseholdOwnerLookup>();
        services.AddScoped<IFirstOwnerBootstrap, FirstOwnerBootstrap>();
        services.AddSingleton<IIdTokenValidator, GoogleIdTokenValidator>();
        services.AddScoped<IRequestAuthenticator, RequestAuthenticator>();
        services.AddScoped<ICommandHandler<AddAllowListEntryCommand, AddAllowListEntryResult>, AddAllowListEntryCommandHandler>();
        services.AddScoped<ICommandHandler<GrantCategoryCommand, GrantCategoryResult>, GrantCategoryCommandHandler>();
        services.AddScoped<ICommandHandler<SignInCommand, SignInResult>, SignInCommandHandler>();
        services.AddScoped<ICommandHandler<DrainOutboxCommand, DrainOutboxResult>, DrainOutboxCommandHandler>();
        services.AddScoped<IValidator<AddAllowListEntryCommand>, AddAllowListEntryValidator>();
        services.AddScoped<IValidator<GrantCategoryCommand>, GrantCategoryValidator>();
        services.AddScoped<IValidator<SignInCommand>, SignInValidator>();
        services.AddScoped<IValidator<DrainOutboxCommand>, DrainOutboxValidator>();
        services.AddScoped<IEndpoint, AddAllowListEntryEndpoint>();
        services.AddScoped<IEndpoint, GrantCategoryEndpoint>();
        services.AddScoped<IEndpoint, SignInEndpoint>();
        services.AddScoped<IEndpoint, DrainOutboxEndpoint>();
        services.AddScoped<IAccessScopeProvider, ComposedAccessScopeProvider>();
        return services;
    }

    public static void EnsureCreated(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.EnsureCreated();
    }

    public static void SeedSampleUsers(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        Add(db, Guid.Parse("11111111-1111-1111-1111-111111111111"), "owner-subject", "Owner");
        Add(db, Guid.Parse("22222222-2222-2222-2222-222222222222"), "partner-subject", "Member");
        Add(db, Guid.Parse("33333333-3333-3333-3333-333333333333"), "family-subject", "Member");
        db.SaveChanges();
    }

    private static void Add(IdentityDbContext db, Guid id, string subject, string role)
    {
        if (db.Entries.Any(entry => entry.Id == id))
        {
            return;
        }

        db.Entries.Add(new EntryRow { Id = id, Subject = subject, Role = role });
    }
}
