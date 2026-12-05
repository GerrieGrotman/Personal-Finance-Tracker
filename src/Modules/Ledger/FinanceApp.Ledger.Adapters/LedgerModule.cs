using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Adapters.Slices.AddAccount;
using FinanceApp.Ledger.Adapters.Slices.ListAccounts;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Application.Slices.ListAccounts;
using FinanceApp.Ledger.Contracts.Api;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters;

public static class LedgerModule
{
    public static IServiceCollection AddLedgerModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Ledger") ?? "Data Source=finance-ledger.db";
        if (connectionString.Contains("Password=", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Refusing a Ledger connection string that contains a password. Use Azure AD for Azure SQL. Do not commit secrets.");
        }

        services.AddDbContext<LedgerDbContext>(options =>
        {
            if (IsSqlite(connectionString))
            {
                options.UseSqlite(connectionString);
            }
            else
            {
                options.UseSqlServer(connectionString);
            }
        });

        services.AddScoped<IAccountRepository, SqlAccountRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IIntegrationEventOutbox, EfLedgerOutbox>();
        services.AddScoped<ICommandHandler<AddAccountCommand, AddAccountResult>, AddAccountCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListAccountsQuery, IReadOnlyList<AccountListItemDto>>, ListAccountsQueryHandler>();
        services.AddScoped<IValidator<AddAccountCommand>, AddAccountValidator>();
        services.AddScoped<IValidator<ListAccountsQuery>, ListAccountsValidator>();
        services.AddScoped<IEndpoint, AddAccountEndpoint>();
        services.AddScoped<IEndpoint, ListAccountsEndpoint>();
        return services;
    }

    public static void EnsureCreated(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreated();
    }

    private static bool IsSqlite(string connectionString) =>
        connectionString.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
        && !connectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase);
}
