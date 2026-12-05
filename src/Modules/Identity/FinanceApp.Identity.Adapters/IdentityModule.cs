using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Identity.Adapters.Google;
using FinanceApp.Identity.Adapters.Persistence;
using FinanceApp.Identity.Adapters.Slices.AddAllowListEntry;
using FinanceApp.Identity.Adapters.Slices.GrantCategory;
using FinanceApp.Identity.Adapters.Slices.SignIn;
using FinanceApp.Identity.Application.Ports;
using FinanceApp.Identity.Application.Slices.AddAllowListEntry;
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
                options.UseSqlServer(connectionString);
            }
        });

        services.AddScoped<IAllowList, SqlAllowList>();
        services.AddSingleton<IIdTokenValidator, GoogleIdTokenValidator>();
        services.AddScoped<ICommandHandler<AddAllowListEntryCommand, AddAllowListEntryResult>, AddAllowListEntryCommandHandler>();
        services.AddScoped<ICommandHandler<GrantCategoryCommand, GrantCategoryResult>, GrantCategoryCommandHandler>();
        services.AddScoped<ICommandHandler<SignInCommand, SignInResult>, SignInCommandHandler>();
        services.AddScoped<IValidator<AddAllowListEntryCommand>, AddAllowListEntryValidator>();
        services.AddScoped<IValidator<GrantCategoryCommand>, GrantCategoryValidator>();
        services.AddScoped<IValidator<SignInCommand>, SignInValidator>();
        services.AddScoped<IEndpoint, AddAllowListEntryEndpoint>();
        services.AddScoped<IEndpoint, GrantCategoryEndpoint>();
        services.AddScoped<IEndpoint, SignInEndpoint>();
        services.AddScoped<IAccessScopeProvider, ComposedAccessScopeProvider>();
        return services;
    }

    public static void EnsureCreated(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.EnsureCreated();
    }
}
