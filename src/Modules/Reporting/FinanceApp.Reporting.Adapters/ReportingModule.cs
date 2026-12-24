using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Reporting.Adapters.Slices.ExportPreset;
using FinanceApp.Reporting.Adapters.Slices.GetCgtProof;
using FinanceApp.Reporting.Adapters.Slices.ExportTransactions;
using FinanceApp.Reporting.Adapters.Slices.GetInterestByAccountMonth;
using FinanceApp.Reporting.Adapters.Slices.GetNetBalance;
using FinanceApp.Reporting.Adapters.Slices.GetSpendingByCardMonth;
using FinanceApp.Reporting.Application.Slices.ExportPreset;
using FinanceApp.Reporting.Application.Slices.GetCgtProof;
using FinanceApp.Reporting.Application.Slices.ExportTransactions;
using FinanceApp.Reporting.Application.Slices.GetInterestByAccountMonth;
using FinanceApp.Reporting.Application.Slices.GetNetBalance;
using FinanceApp.Reporting.Application.Slices.GetSpendingByCardMonth;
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
        services.AddScoped<IScopedQueryHandler<GetSpendingByCardMonthQuery, SpendingReport>, GetSpendingByCardMonthQueryHandler>();
        services.AddScoped<IScopedQueryHandler<GetInterestByAccountMonthQuery, InterestReport>, GetInterestByAccountMonthQueryHandler>();
        services.AddScoped<IScopedQueryHandler<GetNetBalanceQuery, NetBalanceReport>, GetNetBalanceQueryHandler>();
        services.AddScoped<IScopedQueryHandler<ExportPresetQuery, PresetFile>, ExportPresetQueryHandler>();
        services.AddScoped<IScopedQueryHandler<GetCgtProofQuery, CgtProofReport>, GetCgtProofQueryHandler>();
        services.AddScoped<IValidator<ExportTransactionsQuery>, ExportTransactionsValidator>();
        services.AddScoped<IValidator<GetSpendingByCardMonthQuery>, GetSpendingByCardMonthValidator>();
        services.AddScoped<IValidator<GetInterestByAccountMonthQuery>, GetInterestByAccountMonthValidator>();
        services.AddScoped<IValidator<GetNetBalanceQuery>, GetNetBalanceValidator>();
        services.AddScoped<IValidator<ExportPresetQuery>, ExportPresetValidator>();
        services.AddScoped<IValidator<GetCgtProofQuery>, GetCgtProofValidator>();
        services.AddScoped<IEndpoint, ExportTransactionsEndpoint>();
        services.AddScoped<IEndpoint, GetSpendingByCardMonthEndpoint>();
        services.AddScoped<IEndpoint, GetInterestByAccountMonthEndpoint>();
        services.AddScoped<IEndpoint, GetNetBalanceEndpoint>();
        services.AddScoped<IEndpoint, ExportPresetEndpoint>();
        services.AddScoped<IEndpoint, GetCgtProofEndpoint>();
        return services;
    }
}
