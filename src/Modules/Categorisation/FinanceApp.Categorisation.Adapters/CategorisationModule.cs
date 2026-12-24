using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Adapters.Persistence;
using FinanceApp.Categorisation.Adapters.Slices.AddArea;
using FinanceApp.Categorisation.Adapters.Slices.AddCategory;
using FinanceApp.Categorisation.Adapters.Slices.ApproveRule;
using FinanceApp.Categorisation.Adapters.Slices.DryRunRule;
using FinanceApp.Categorisation.Adapters.Slices.ListAreas;
using FinanceApp.Categorisation.Adapters.Slices.ListCategories;
using FinanceApp.Categorisation.Adapters.Slices.ListPendingRules;
using FinanceApp.Categorisation.Adapters.Slices.ListTriage;
using FinanceApp.Categorisation.Adapters.Slices.MarkMixedSupplier;
using FinanceApp.Categorisation.Adapters.Slices.ResolveTriage;
using FinanceApp.Categorisation.Adapters.Slices.ImportRules;
using FinanceApp.Categorisation.Adapters.Slices.ProposeRule;
using FinanceApp.Categorisation.Adapters.Slices.RejectRule;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;
using FinanceApp.Categorisation.Application.Slices.AddArea;
using FinanceApp.Categorisation.Application.Slices.AddCategory;
using FinanceApp.Categorisation.Application.Slices.ApproveRule;
using FinanceApp.Categorisation.Application.Slices.DryRunRule;
using FinanceApp.Categorisation.Application.Slices.ListAreas;
using FinanceApp.Categorisation.Application.Slices.ListCategories;
using FinanceApp.Categorisation.Application.Slices.ListPendingRules;
using FinanceApp.Categorisation.Application.Slices.ListTriage;
using FinanceApp.Categorisation.Application.Slices.MarkMixedSupplier;
using FinanceApp.Categorisation.Application.Slices.ResolveTriage;
using FinanceApp.Categorisation.Application.Slices.OnTransactionsRecorded;
using FinanceApp.Categorisation.Application.Slices.ImportRules;
using FinanceApp.Categorisation.Application.Slices.ProposeRule;
using FinanceApp.Categorisation.Application.Slices.RejectRule;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Categorisation.Contracts.Events;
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

        services.AddScoped<ICatalogue, SqlCatalogue>();
        services.AddScoped<ICatalogueOutbox, SqlCatalogueOutbox>();
        services.AddScoped<OnTransactionsRecordedHandler>();
        services.AddScoped<IOutboxMessageHandler, TransactionsRecordedOutboxConsumer>();
        services.AddScoped<IModuleOutbox, CategorisationOutboxDrainer>();
        services.AddScoped<ICategorisationQueries, SqlCategorisationQueries>();
        services.AddScoped<IClassificationDecidedHandler, NoOpClassificationDecidedHandler>();
        services.AddScoped<ICategorisationApi, RulesCategorisationApi>();
        services.AddScoped<ICommandHandler<AddCategoryCommand, AddCategoryResult>, AddCategoryCommandHandler>();
        services.AddScoped<ICommandHandler<AddAreaCommand, AddAreaResult>, AddAreaCommandHandler>();
        services.AddScoped<ICommandHandler<ProposeRuleCommand, ProposeRuleResult>, ProposeRuleCommandHandler>();
        services.AddScoped<ICommandHandler<ImportRulesCommand, ImportRulesResult>, ImportRulesCommandHandler>();
        services.AddScoped<ICommandHandler<ApproveRuleCommand, ApproveRuleResult>, ApproveRuleCommandHandler>();
        services.AddScoped<ICommandHandler<RejectRuleCommand, RejectRuleResult>, RejectRuleCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListPendingRulesQuery, IReadOnlyList<PendingRuleItem>>, ListPendingRulesQueryHandler>();
        services.AddScoped<IScopedQueryHandler<ListCategoriesQuery, IReadOnlyList<CategoryListItem>>, ListCategoriesQueryHandler>();
        services.AddScoped<IScopedQueryHandler<ListAreasQuery, IReadOnlyList<AreaListItem>>, ListAreasQueryHandler>();
        services.AddScoped<IScopedQueryHandler<DryRunRuleQuery, DryRunRuleResult>, DryRunRuleQueryHandler>();
        services.AddScoped<IScopedQueryHandler<ListTriageQuery, IReadOnlyList<TriageItem>>, ListTriageQueryHandler>();
        services.AddScoped<ICommandHandler<ResolveTriageCommand, ResolveTriageResult>, ResolveTriageCommandHandler>();
        services.AddScoped<ICommandHandler<MarkMixedSupplierCommand, MarkMixedSupplierResult>, MarkMixedSupplierCommandHandler>();
        services.AddScoped<IValidator<AddCategoryCommand>, AddCategoryValidator>();
        services.AddScoped<IValidator<AddAreaCommand>, AddAreaValidator>();
        services.AddScoped<IValidator<ProposeRuleCommand>, ProposeRuleValidator>();
        services.AddScoped<IValidator<ImportRulesCommand>, ImportRulesValidator>();
        services.AddScoped<IValidator<ApproveRuleCommand>, ApproveRuleValidator>();
        services.AddScoped<IValidator<RejectRuleCommand>, RejectRuleValidator>();
        services.AddScoped<IValidator<ListPendingRulesQuery>, ListPendingRulesValidator>();
        services.AddScoped<IValidator<ListCategoriesQuery>, ListCategoriesValidator>();
        services.AddScoped<IValidator<ListAreasQuery>, ListAreasValidator>();
        services.AddScoped<IValidator<DryRunRuleQuery>, DryRunRuleValidator>();
        services.AddScoped<IValidator<ListTriageQuery>, ListTriageValidator>();
        services.AddScoped<IValidator<ResolveTriageCommand>, ResolveTriageValidator>();
        services.AddScoped<IValidator<MarkMixedSupplierCommand>, MarkMixedSupplierValidator>();
        services.AddScoped<IEndpoint, AddCategoryEndpoint>();
        services.AddScoped<IEndpoint, AddAreaEndpoint>();
        services.AddScoped<IEndpoint, ProposeRuleEndpoint>();
        services.AddScoped<IEndpoint, ImportRulesEndpoint>();
        services.AddScoped<IEndpoint, ApproveRuleEndpoint>();
        services.AddScoped<IEndpoint, RejectRuleEndpoint>();
        services.AddScoped<IEndpoint, ListPendingRulesEndpoint>();
        services.AddScoped<IEndpoint, ListCategoriesEndpoint>();
        services.AddScoped<IEndpoint, ListAreasEndpoint>();
        services.AddScoped<IEndpoint, DryRunRuleEndpoint>();
        services.AddScoped<IEndpoint, ListTriageEndpoint>();
        services.AddScoped<IEndpoint, ResolveTriageEndpoint>();
        services.AddScoped<IEndpoint, MarkMixedSupplierEndpoint>();
        return services;
    }

    public static void EnsureCreated(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CategorisationDbContext>();
        db.Database.EnsureCreated();
        if (!db.Categories.Any(row => row.Id == ChartOfAccounts.UnallocatedId))
        {
            db.Categories.Add(new CategoryRow
            {
                Id = ChartOfAccounts.UnallocatedId,
                Name = "Unallocated",
                AccountGroup = ChartOfAccounts.Unallocated,
                CountsInSpending = true
            });
            db.SaveChanges();
        }
    }
}
