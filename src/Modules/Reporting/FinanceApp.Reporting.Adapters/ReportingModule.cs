using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Reporting.Adapters.Slices.ExportTransactions;
using FinanceApp.Reporting.Application.Slices.ExportTransactions;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Reporting.Adapters;

public static class ReportingModule
{
    public static IServiceCollection AddReportingModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddScoped<IScopedQueryHandler<ExportTransactionsQuery, ExportFile>, ExportTransactionsQueryHandler>();
        services.AddScoped<IValidator<ExportTransactionsQuery>, ExportTransactionsValidator>();
        services.AddScoped<IEndpoint, ExportTransactionsEndpoint>();
        return services;
    }
}
