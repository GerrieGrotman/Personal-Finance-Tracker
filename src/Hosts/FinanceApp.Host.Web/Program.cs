using FinanceApp.ApiClient;
using FinanceApp.Host.Web;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped<UserSession>();
builder.Services.AddScoped<AuthHeaderHandler>();
builder.Services.AddScoped(sp =>
{
    var configured = builder.Configuration["ApiBaseUrl"] ?? "http://localhost:7071/api/";
    return new HttpClient(sp.GetRequiredService<AuthHeaderHandler>())
    {
        BaseAddress = new Uri(configured)
    };
});
builder.Services.AddScoped<FinanceApiClient>();

await builder.Build().RunAsync();
