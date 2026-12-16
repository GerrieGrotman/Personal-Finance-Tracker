using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace FinanceApp.Host.Desktop;

public static class GoogleDesktopSignIn
{
    public const string RedirectUri = "http://127.0.0.1:8745/";

    public static void Apply(HttpClient http, string idToken)
    {
        http.DefaultRequestHeaders.Remove("X-User-Id");
        http.DefaultRequestHeaders.Remove("X-App-Owner");
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", idToken);
    }

    public static async Task<string> ResolveAsync(CancellationToken cancellationToken)
    {
        var existing = Environment.GetEnvironmentVariable("DESKTOP_ID_TOKEN");
        if (!string.IsNullOrWhiteSpace(existing))
        {
            return existing.Trim();
        }

        var clientId = Environment.GetEnvironmentVariable("DESKTOP_GOOGLE_CLIENT_ID");
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new InvalidOperationException("Set DESKTOP_ID_TOKEN or DESKTOP_GOOGLE_CLIENT_ID. The desktop worker sends a Google ID token.");
        }

        return await LoopbackAsync(clientId.Trim(), Environment.GetEnvironmentVariable("DESKTOP_GOOGLE_CLIENT_SECRET"), cancellationToken);
    }

    public static string Verifier() => Base64Url(RandomNumberGenerator.GetBytes(32));

    public static string Challenge(string verifier) => Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    public static string AuthorizeUrl(string clientId, string redirectUri, string challenge, string state) =>
        "https://accounts.google.com/o/oauth2/v2/auth"
        + "?client_id=" + Uri.EscapeDataString(clientId)
        + "&redirect_uri=" + Uri.EscapeDataString(redirectUri)
        + "&response_type=code"
        + "&scope=" + Uri.EscapeDataString("openid")
        + "&code_challenge=" + Uri.EscapeDataString(challenge)
        + "&code_challenge_method=S256"
        + "&state=" + Uri.EscapeDataString(state)
        + "&nonce=" + Uri.EscapeDataString(state)
        + "&prompt=select_account";

    public static string? IdTokenFromJson(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.TryGetProperty("id_token", out var token) ? token.GetString() : null;
    }

    public static FormUrlEncodedContent TokenRequest(string clientId, string redirectUri, string code, string verifier, string? clientSecret)
    {
        var fields = new List<KeyValuePair<string, string>>
        {
            new("code", code),
            new("client_id", clientId),
            new("redirect_uri", redirectUri),
            new("grant_type", "authorization_code"),
            new("code_verifier", verifier),
        };
        if (!string.IsNullOrWhiteSpace(clientSecret))
        {
            fields.Add(new("client_secret", clientSecret));
        }

        return new FormUrlEncodedContent(fields);
    }

    private static async Task<string> LoopbackAsync(string clientId, string? clientSecret, CancellationToken cancellationToken)
    {
        var verifier = Verifier();
        var state = Verifier();
        var url = AuthorizeUrl(clientId, RedirectUri, Challenge(verifier), state);
        using var listener = new HttpListener();
        listener.Prefixes.Add(RedirectUri);
        try
        {
            listener.Start();
        }
        catch (HttpListenerException ex)
        {
            throw new InvalidOperationException("Port 8745 is in use. Set DESKTOP_ID_TOKEN instead.", ex);
        }

        OpenBrowser(url);
        var context = await listener.GetContextAsync().WaitAsync(cancellationToken);
        var query = context.Request.QueryString;
        var returnedState = query["state"];
        var code = query["code"];
        var oauthError = query["error"];
        var responseBytes = Encoding.UTF8.GetBytes("<html><body><p>You can close this window.</p></body></html>");
        context.Response.ContentType = "text/html";
        context.Response.ContentLength64 = responseBytes.Length;
        await context.Response.OutputStream.WriteAsync(responseBytes, cancellationToken);
        context.Response.Close();
        if (!string.Equals(returnedState, state, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(code))
        {
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(oauthError)
                ? "Google did not return a sign-in code."
                : "Google refused the sign-in.");
        }

        using var http = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://oauth2.googleapis.com/token")
        {
            Content = TokenRequest(clientId, RedirectUri, code, verifier, clientSecret),
        };
        using var response = await http.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var idToken = IdTokenFromJson(body);
        if (!response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(idToken))
        {
            throw new InvalidOperationException("Google did not return an ID token. The client id must be the one the API trusts.");
        }

        return idToken;
    }

    private static void OpenBrowser(string url)
    {
        if (OperatingSystem.IsWindows())
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            return;
        }

        Process.Start(OperatingSystem.IsMacOS() ? "open" : "xdg-open", url);
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
