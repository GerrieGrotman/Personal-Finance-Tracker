using FinanceApp.BuildingBlocks.Infrastructure;
using FinanceApp.Ledger.Adapters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWorkerDefaults()
    .ConfigureServices((context, services) =>
    {
        services.AddFinanceInfrastructure();
        services.AddLedgerModule(context.Configuration);
    })
    .Build();

var configuration = host.Services.GetRequiredService<IConfiguration>();
if (string.Equals(configuration["Database:EnsureCreated"], "true", StringComparison.OrdinalIgnoreCase))
{
    LedgerModule.EnsureCreated(host.Services);
}

host.Run();
