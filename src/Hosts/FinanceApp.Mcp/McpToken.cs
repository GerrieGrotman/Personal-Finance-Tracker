using System.Security.Cryptography;
using System.Text;

namespace FinanceApp.Mcp;

internal static class McpToken
{
    public static bool Matches(string configured, string presented)
    {
        var left = SHA256.HashData(Encoding.UTF8.GetBytes(configured));
        var right = SHA256.HashData(Encoding.UTF8.GetBytes(presented));
        return CryptographicOperations.FixedTimeEquals(left, right);
    }

    public static string? Bearer(string? authorization)
    {
        if (string.IsNullOrWhiteSpace(authorization))
        {
            return null;
        }

        const string prefix = "Bearer ";
        return authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? authorization[prefix.Length..].Trim()
            : null;
    }
}
