using Microsoft.Extensions.Configuration;

namespace FinanceApp.Identity.Adapters.Google;

/// <summary>
/// Production must validate Google ID tokens. The stub user id is a local convenience only.
/// </summary>
public static class ApiAuthPolicy
{
    public const string Stub = "Stub";
    public const string Google = "Google";

    public static string ResolveMode(string? environmentName, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var configured = configuration["Auth:Mode"];
        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured.Trim();
        }

        return IsProduction(environmentName) ? Google : Stub;
    }

    public static void EnsureSafe(string? environmentName, IConfiguration configuration)
    {
        var mode = ResolveMode(environmentName, configuration);
        var clientId = configuration["Auth:Google:ClientId"];
        if (!IsProduction(environmentName))
        {
            return;
        }

        if (string.Equals(mode, Stub, StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(clientId))
        {
            throw new InvalidOperationException(
                "Production requires Auth:Mode=Google and Auth:Google:ClientId. The stub user id is refused.");
        }
    }

    public static bool IsProduction(string? environmentName) =>
        string.Equals(environmentName, "Production", StringComparison.OrdinalIgnoreCase);
}
