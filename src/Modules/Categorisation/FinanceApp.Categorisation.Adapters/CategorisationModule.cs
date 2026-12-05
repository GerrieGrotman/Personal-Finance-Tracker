using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Adapters.Persistence;
using FinanceApp.Categorisation.Adapters.Slices.AddArea;
using FinanceApp.Categorisation.Adapters.Slices.AddCategory;
using FinanceApp.Categorisation.Adapters.Slices.ApproveRule;
using FinanceApp.Categorisation.Adapters.Slices.ListPendingRules;
using FinanceApp.Categorisation.Adapters.Slices.ProposeRule;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.AddArea;
using FinanceApp.Categorisation.Application.Slices.AddCategory;
using FinanceApp.Categorisation.Application.Slices.ApproveRule;
using FinanceApp.Categorisation.Application.Slices.ListPendingRules;
using FinanceApp.Categorisation.Application.Slices.ProposeRule;
using FinanceApp.Categorisation.Contracts;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Categorisation.Adapters;

public static class CategorisationModule
{
    public static IServiceCollection AddCategorisationModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        var connectionString = configuration.GetConnectionString("Categorisation") ?? "Data Source=finance-categorisation.db";
        if (connectionString.Contains("Password=", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Refusing a Categorisation connection string that contains a password.");
        }

        services.AddDbContext<CategorisationDbContext>(options =>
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

        services.AddScoped<ICatalogue, SqlCatalogue>();
        services.AddScoped<ICategorisationApi, RulesCategorisationApi>();
        services.AddScoped<ICommandHandler<AddCategoryCommand, AddCategoryResult>, AddCategoryCommandHandler>();
        services.AddScoped<ICommandHandler<AddAreaCommand, AddAreaResult>, AddAreaCommandHandler>();
        services.AddScoped<ICommandHandler<ProposeRuleCommand, ProposeRuleResult>, ProposeRuleCommandHandler>();
        services.AddScoped<ICommandHandler<ApproveRuleCommand, ApproveRuleResult>, ApproveRuleCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListPendingRulesQuery, IReadOnlyList<PendingRuleItem>>, ListPendingRulesQueryHandler>();
        services.AddScoped<IValidator<AddCategoryCommand>, AddCategoryValidator>();
        services.AddScoped<IValidator<AddAreaCommand>, AddAreaValidator>();
        services.AddScoped<IValidator<ProposeRuleCommand>, ProposeRuleValidator>();
        services.AddScoped<IValidator<ApproveRuleCommand>, ApproveRuleValidator>();
        services.AddScoped<IValidator<ListPendingRulesQuery>, ListPendingRulesValidator>();
        services.AddScoped<IEndpoint, AddCategoryEndpoint>();
        services.AddScoped<IEndpoint, AddAreaEndpoint>();
        services.AddScoped<IEndpoint, ProposeRuleEndpoint>();
        services.AddScoped<IEndpoint, ApproveRuleEndpoint>();
        services.AddScoped<IEndpoint, ListPendingRulesEndpoint>();
        return services;
    }

    public static void EnsureCreated(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        scope.ServiceProvider.GetRequiredService<CategorisationDbContext>().Database.EnsureCreated();
    }
}
