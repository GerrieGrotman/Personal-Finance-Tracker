using System.Net.Http.Json;
using System.Text.Json;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.ApiClient;

public sealed class FinanceApiException(int statusCode, string body) : Exception($"API returned {statusCode}: {body}")
{
    public int StatusCode { get; } = statusCode;

    public string Body { get; } = body;
}

public sealed class FinanceApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<AccountListItemDto>> ListAccountsAsync(
        string? displayNameContains,
        CancellationToken cancellationToken)
    {
        var path = string.IsNullOrWhiteSpace(displayNameContains)
            ? "accounts"
            : "accounts?displayNameContains=" + Uri.EscapeDataString(displayNameContains);
        using var response = await http.GetAsync(path, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new FinanceApiException((int)response.StatusCode, body);
        }

        return JsonSerializer.Deserialize<List<AccountListItemDto>>(body, Json) ?? [];
    }

    public async Task<AddAccountResponse> AddAccountAsync(AddAccountRequest request, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync("accounts", request, Json, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new FinanceApiException((int)response.StatusCode, body);
        }

        return JsonSerializer.Deserialize<AddAccountResponse>(body, Json)
            ?? throw new FinanceApiException((int)response.StatusCode, "Empty response.");
    }
}
