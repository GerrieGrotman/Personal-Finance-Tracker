using FinanceApp.Documents.Adapters.Storage;
using FinanceApp.Documents.Application.Ports;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Documents.Adapters;

public static class DocumentsModule
{
    public static IServiceCollection AddDocumentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        if (string.Equals(configuration["Documents:FileStore"], "Drive", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IDocumentFileStore, DriveDocumentFileStore>();
        }
        else
        {
            services.AddSingleton<IDocumentFileStore, MemoryDocumentFileStore>();
        }

        return services;
    }
}
