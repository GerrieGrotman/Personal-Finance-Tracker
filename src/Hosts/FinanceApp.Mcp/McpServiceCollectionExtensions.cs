using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Mcp;

public static class McpServiceCollectionExtensions
{
    public static IServiceCollection AddFinanceMcp(this IServiceCollection services)
    {
        services.AddScoped<McpGateway>();
        return services;
    }
}
