using FinanceApp.Categorisation.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Categorisation.Adapters;

public static class CategorisationModule
{
    public static IServiceCollection AddCategorisationModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddSingleton<ICategorisationApi, NoOpCategorisationApi>();
        return services;
    }
}
