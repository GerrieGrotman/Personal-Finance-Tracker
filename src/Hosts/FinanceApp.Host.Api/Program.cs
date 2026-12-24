using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.Categorisation.Adapters;
using FinanceApp.Documents.Adapters;
using FinanceApp.Identity.Adapters;
using FinanceApp.Identity.Adapters.Google;
using FinanceApp.Ledger.Adapters;
using FinanceApp.Mcp;
using FinanceApp.Reporting.Adapters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        services.AddFinanceInfrastructure();
        services.AddCategorisationModule(context.Configuration);
        services.AddIdentityModule(context.Configuration);
        services.AddLedgerModule(context.Configuration);
        services.AddReportingModule(context.Configuration);
        services.AddDocumentsModule(context.Configuration);
        services.AddFinanceMcp();
    })
    .Build();

var environment = host.Services.GetRequiredService<IHostEnvironment>();
var configuration = host.Services.GetRequiredService<IConfiguration>();
ApiAuthPolicy.EnsureSafe(environment.EnvironmentName, configuration);
if (string.Equals(configuration["Database:EnsureCreated"], "true", StringComparison.OrdinalIgnoreCase))
{
    LedgerModule.EnsureCreated(host.Services);
    CategorisationModule.EnsureCreated(host.Services);
    IdentityModule.EnsureCreated(host.Services);
    DocumentsModule.EnsureCreated(host.Services);
}

host.Run();
