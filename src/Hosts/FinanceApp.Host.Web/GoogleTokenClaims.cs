using System.Text;
using System.Text.Json;

namespace FinanceApp.Host.Web;

/// <summary>
/// Reads display claims (email, name, expiry) from a Google ID token for showing who is signed in.
/// This is display only: the API verifies the token's signature. Nothing here is trusted for access.
/// </summary>
public static class GoogleTokenClaims
{
    public sealed record Claims(string? Email, string? Name, DateTimeOffset? Expires);

    public static Claims Read(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return new Claims(null, null, null);
        }

        var parts = token.Split('.');
        if (parts.Length != 3)
        {
            return new Claims(null, null, null);
        }

        try
        {
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + ((4 - (payload.Length % 4)) % 4), '=');
            using var document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
            var root = document.RootElement;
            var email = Text(root, "email");
            var name = Text(root, "name");
            DateTimeOffset? expires = root.TryGetProperty("exp", out var exp) && exp.TryGetInt64(out var seconds)
                ? DateTimeOffset.FromUnixTimeSeconds(seconds)
                : null;
            return new Claims(email, name, expires);
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            return new Claims(null, null, null);
        }
    }

    private static string? Text(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;
}
