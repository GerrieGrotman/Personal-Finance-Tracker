using System.Net.Http.Json;
using System.Text.Json;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.ApiClient;

public sealed class FinanceApiException(int statusCode, string body) : Exception($"API returned {statusCode}: {body}")
{
    public int StatusCode { get; } = statusCode;

    public string Body { get; } = body;
}

public sealed record CategoryItemDto(Guid CategoryId, string Name);

public sealed record AreaItemDto(Guid AreaId, string Name);

public sealed record PendingRuleDto(Guid RuleId, string Token, Guid CategoryId, int Priority);

public sealed record PastChoiceDto(Guid AccountId, int Count);

public sealed record TriageItemDto(Guid TransactionId, DateOnly Date, string Description, decimal Amount, string Reason, IReadOnlyList<PastChoiceDto> PastChoices, Guid? SlipId = null, Guid? LineId = null, decimal AllocatedPercent = 0, decimal RemainingPercent = 100, bool StaffPayment = false, string? WorkNote = null);

public sealed record SlipLineDto(Guid LineId, string Text, decimal Amount, Guid? ChartId, bool Remainder);

public sealed record SlipPageDto(int PageNumber, string Role);

public sealed record SlipItemDto(Guid SlipId, string FileId, string Supplier, DateOnly CapturedOn, string Kind, bool Cash, decimal Total, decimal Vat, decimal Discount, bool Linked, IReadOnlyList<SlipLineDto> Lines, IReadOnlyList<SlipPageDto>? Pages = null);

public sealed record SlipMatchCandidateDto(Guid TransactionId, DateOnly Date, string Description, decimal Amount, string? CardLast4, int Score);

public sealed record SlipMatchSuggestionDto(bool Ambiguous, bool AutoConfirmed, IReadOnlyList<SlipMatchCandidateDto> Candidates);

public sealed record DryRunDto(int Version, IReadOnlyList<string> Descriptions);

public sealed record RevealedNumberDto(string Number, string Masked);

public sealed record SignInDto(Guid UserId, string Subject, string Role, IReadOnlyList<Guid> CategoryIds);

public sealed record ExportDto(string FileName, string ContentBase64);

public sealed record SpendingReportDto(IReadOnlyList<string> Months, IReadOnlyList<SpendingLineDto> Lines, decimal GrandTotal, IReadOnlyList<SpendingDetailDto> Details, string? WorkbookBase64);

public sealed record SpendingLineDto(string Key, string Label, string AccountName, IReadOnlyList<decimal> Amounts, decimal Total);

public sealed record SpendingDetailDto(DateOnly Date, string Description, decimal Amount, string AccountName);

public sealed record InterestReportDto(decimal Net, decimal MonthlyAverage, string Headline, IReadOnlyList<string> AccountNames, IReadOnlyList<Guid> AccountIds, IReadOnlyList<InterestMonthDto> Rows, IReadOnlyList<string> Insights, IReadOnlyList<InterestDetailDto> Details, string? WorkbookBase64);

public sealed record InterestMonthDto(string Month, IReadOnlyList<InterestCellDto> Cells, string Total);

public sealed record InterestCellDto(string Text, decimal? Amount, decimal? Charged, decimal? Rebate, decimal? Received, decimal? Fees);

public sealed record InterestDetailDto(DateOnly Date, string Description, decimal Amount, string Kind);

public sealed record NetBalanceReportDto(decimal Household, IReadOnlyList<OwnerTotalDto> Owners, IReadOnlyList<AccountTotalDto> Accounts, IReadOnlyList<MonthTotalDto> Trend, string? WorkbookBase64);

public sealed record OwnerTotalDto(Guid OwnerId, decimal Balance);

public sealed record AccountTotalDto(string Name, Guid OwnerId, decimal? Balance, DateOnly? AsOf);

public sealed record MonthTotalDto(string Month, decimal? Balance);

public sealed record StatementGapDto(Guid AccountId, string DisplayName, IReadOnlyList<string> Notices, decimal? EarliestOpeningBalance, decimal? CurrentBalance, DateOnly? CurrentAsOf);

public sealed record StatementFileDownload(byte[] Content, string FileName, string ContentType);

public sealed class FinanceApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task<List<AccountListItemDto>> ListAccountsAsync(string? displayNameContains, CancellationToken cancellationToken)
    {
        var path = string.IsNullOrWhiteSpace(displayNameContains)
            ? "accounts"
            : "accounts?displayNameContains=" + Uri.EscapeDataString(displayNameContains);
        return GetAsync<List<AccountListItemDto>>(path, cancellationToken);
    }

    public async Task<AddAccountResponse> AddAccountAsync(AddAccountRequest request, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync("accounts", request, Json, cancellationToken);
        return await ReadAsync<AddAccountResponse>(response, cancellationToken);
    }

    public Task ShareAccountAsync(ShareAccountRequest request, CancellationToken cancellationToken) =>
        PostAsync("account-shares", request, cancellationToken);

    public Task RecordBalanceAsync(Guid accountId, DateOnly date, decimal balance, CancellationToken cancellationToken) =>
        PostAsync("balances", new { accountId, date, balance }, cancellationToken);

    public Task ImportStatementAsync(ImportStatementRequest request, CancellationToken cancellationToken) =>
        PostAsync("statements", request, cancellationToken);

    public Task<List<StatementGapDto>> ListStatementGapsAsync(Guid? accountId, CancellationToken cancellationToken) =>
        GetAsync<List<StatementGapDto>>(accountId is Guid id ? "statement-gaps?accountId=" + id : "statement-gaps", cancellationToken);

    public Task<List<StatementListItemDto>> ListStatementsAsync(Guid? accountId, CancellationToken cancellationToken) =>
        GetAsync<List<StatementListItemDto>>(accountId is Guid id ? "statements?accountId=" + id : "statements", cancellationToken);

    public async Task<StatementFileDownload> DownloadStatementAsync(Guid statementId, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync("statements/" + statementId + "/file", cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new FinanceApiException((int)response.StatusCode, body);
        }

        var bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        var fileName = response.Content.Headers.ContentDisposition?.FileName?.Trim('"') ?? "statement.bin";
        var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
        return new StatementFileDownload(bytes, fileName, contentType);
    }

    public Task<List<CardListItemDto>> ListCardsAsync(CancellationToken cancellationToken) =>
        GetAsync<List<CardListItemDto>>("cards", cancellationToken);

    public Task AddCardAsync(AddCardRequest request, CancellationToken cancellationToken) =>
        PostAsync("cards", request, cancellationToken);

    public async Task RemoveCardAsync(Guid cardId, CancellationToken cancellationToken)
    {
        using var response = await http.DeleteAsync("cards/" + cardId, cancellationToken);
        await ReadAsync<object>(response, cancellationToken);
    }

    public Task<List<TransactionListItemDto>> ListTransactionsAsync(Guid? accountId, DateOnly? from, DateOnly? to, string? text, CancellationToken cancellationToken)
    {
        var query = new List<string>();
        if (accountId is Guid id)
        {
            query.Add("accountId=" + id);
        }

        if (from is DateOnly start)
        {
            query.Add("from=" + start.ToString("yyyy-MM-dd"));
        }

        if (to is DateOnly end)
        {
            query.Add("to=" + end.ToString("yyyy-MM-dd"));
        }

        if (!string.IsNullOrWhiteSpace(text))
        {
            query.Add("text=" + Uri.EscapeDataString(text));
        }

        var path = query.Count == 0 ? "transactions" : "transactions?" + string.Join('&', query);
        return GetAsync<List<TransactionListItemDto>>(path, cancellationToken);
    }

    public Task<List<CategoryItemDto>> ListCategoriesAsync(CancellationToken cancellationToken) =>
        GetAsync<List<CategoryItemDto>>("categories", cancellationToken);

    public Task<List<AreaItemDto>> ListAreasAsync(CancellationToken cancellationToken) =>
        GetAsync<List<AreaItemDto>>("areas", cancellationToken);

    public Task AddAreaAsync(string name, CancellationToken cancellationToken) =>
        PostAsync("areas", new { name }, cancellationToken);

    public Task AddCategoryAsync(string name, CancellationToken cancellationToken) =>
        AddCategoryAsync(name, null, cancellationToken);

    public Task AddCategoryAsync(string name, string? bucket, CancellationToken cancellationToken) =>
        PostAsync("categories", new { name, bucket }, cancellationToken);

    public Task ProposeRuleAsync(string token, Guid categoryId, int priority, string source, CancellationToken cancellationToken) =>
        PostAsync("rules", new { token, categoryId, priority, source }, cancellationToken);

    public Task<List<PendingRuleDto>> ListPendingRulesAsync(CancellationToken cancellationToken) =>
        GetAsync<List<PendingRuleDto>>("rules/pending", cancellationToken);

    public Task ApproveRuleAsync(Guid ruleId, CancellationToken cancellationToken) =>
        PostAsync("rules/" + ruleId + "/approve", new { }, cancellationToken);

    public Task<List<TriageItemDto>> ListTriageAsync(CancellationToken cancellationToken) =>
        GetAsync<List<TriageItemDto>>("triage", cancellationToken);

    public Task ResolveTriageAsync(Guid transactionId, Guid accountId, string token, string level, CancellationToken cancellationToken) =>
        PostAsync("triage", new { transactionId, accountId, token, level }, cancellationToken);

    public Task<List<SlipItemDto>> ListSlipsAsync(CancellationToken cancellationToken) =>
        GetAsync<List<SlipItemDto>>("slips", cancellationToken);

    public Task CaptureSlipAsync(object body, CancellationToken cancellationToken) =>
        PostAsync("slips", body, cancellationToken);

    public Task AllocateSlipLineAsync(Guid slipId, Guid lineId, Guid chartId, CancellationToken cancellationToken) =>
        PostAsync("slips/lines", new { slipId, lineId, chartId }, cancellationToken);

    public Task MatchSlipAsync(Guid slipId, Guid transactionId, CancellationToken cancellationToken) =>
        PostAsync("slips/match", new { slipId, transactionId }, cancellationToken);

    public Task<SlipMatchSuggestionDto> SuggestSlipMatchesAsync(Guid slipId, CancellationToken cancellationToken) =>
        GetAsync<SlipMatchSuggestionDto>($"slips/{slipId}/matches", cancellationToken);

    public Task<TransactionDetailDto> GetTransactionAsync(Guid transactionId, CancellationToken cancellationToken) =>
        GetAsync<TransactionDetailDto>("transactions/" + transactionId, cancellationToken);

    public Task SplitTransactionAsync(Guid transactionId, IReadOnlyList<(Guid ChartId, decimal Amount)> lines, CancellationToken cancellationToken) =>
        SplitTransactionAsync(transactionId, lines.Select(line => new AllocationItemDto(line.ChartId, line.Amount, null, null)).ToArray(), false, null, cancellationToken);

    public Task SplitTransactionAsync(Guid transactionId, IReadOnlyList<AllocationItemDto> lines, bool staffPayment, string? workNote, CancellationToken cancellationToken) =>
        PostAsync("transactions/split", new { transactionId, staffPayment, workNote, lines = lines.Select(line => new { chartId = line.ChartId, amount = line.Amount, percentage = line.Percentage, note = line.Note }) }, cancellationToken);

    public Task RejectRuleAsync(Guid ruleId, CancellationToken cancellationToken) =>
        PostAsync("rules/" + ruleId + "/reject", new { }, cancellationToken);

    public Task<DryRunDto> DryRunRuleAsync(Guid ruleId, DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
        GetAsync<DryRunDto>($"rules/{ruleId}/dry-run?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}", cancellationToken);

    public Task GrantCategoryAsync(string subject, Guid categoryId, CancellationToken cancellationToken) =>
        PostAsync("category-grants", new { subject, categoryId }, cancellationToken);

    /// <summary>Sends one request so a cold API and a paused database start waking before the person signs in.</summary>
    /// <returns>False while the API answers with a server error, for example while the database is still resuming.</returns>
    public async Task<bool> WarmUpAsync(CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync("accounts", cancellationToken);
        return (int)response.StatusCode < 500;
    }

    public Task<RevealedNumberDto> RevealAccountNumberAsync(Guid accountId, CancellationToken cancellationToken) =>
        GetAsync<RevealedNumberDto>($"accounts/{accountId}/number", cancellationToken);

    public Task<RevealedNumberDto> RevealCardNumberAsync(Guid cardId, CancellationToken cancellationToken) =>
        GetAsync<RevealedNumberDto>($"cards/{cardId}/number", cancellationToken);

    public Task<SignInDto> SignInAsync(string token, CancellationToken cancellationToken) =>
        PostReadAsync<SignInDto>("sign-in", new { token }, cancellationToken);

    public Task<ExportDto> ExportTransactionsAsync(DateOnly from, DateOnly to, string? text, CancellationToken cancellationToken) =>
        PostReadAsync<ExportDto>("exports/transactions", new { from, to, text }, cancellationToken);

    public Task<SpendingReportDto> SpendingAsync(DateOnly from, DateOnly to, bool includeFarm, string? cardKey, string? month, bool export, CancellationToken cancellationToken)
    {
        var path = $"reports/spending?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&includeFarm={includeFarm.ToString().ToLowerInvariant()}&export={export.ToString().ToLowerInvariant()}";
        if (!string.IsNullOrWhiteSpace(cardKey))
        {
            path += "&cardKey=" + Uri.EscapeDataString(cardKey);
        }

        if (!string.IsNullOrWhiteSpace(month))
        {
            path += "&month=" + Uri.EscapeDataString(month);
        }

        return GetAsync<SpendingReportDto>(path, cancellationToken);
    }

    public Task<InterestReportDto> InterestAsync(DateOnly from, DateOnly to, Guid? accountId, string? month, bool includeFees, bool expanded, bool export, CancellationToken cancellationToken)
    {
        var path = $"reports/interest?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&includeFees={includeFees.ToString().ToLowerInvariant()}&expanded={expanded.ToString().ToLowerInvariant()}&export={export.ToString().ToLowerInvariant()}";
        if (accountId is Guid id)
        {
            path += "&accountId=" + id;
        }

        if (!string.IsNullOrWhiteSpace(month))
        {
            path += "&month=" + Uri.EscapeDataString(month);
        }

        return GetAsync<InterestReportDto>(path, cancellationToken);
    }

    public Task<NetBalanceReportDto> NetBalanceAsync(DateOnly from, DateOnly to, bool export, CancellationToken cancellationToken) =>
        GetAsync<NetBalanceReportDto>($"reports/net-balance?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}&export={export.ToString().ToLowerInvariant()}", cancellationToken);

    public Task<ExportDto> PresetAsync(string preset, int taxYear, CancellationToken cancellationToken) =>
        GetAsync<ExportDto>($"reports/presets/{preset}?taxYear={taxYear}", cancellationToken);

    private async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken) where T : class
    {
        using var response = await http.GetAsync(path, cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    private async Task PostAsync(string path, object body, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync(path, body, Json, cancellationToken);
        await ReadAsync<object>(response, cancellationToken);
    }

    private async Task<T> PostReadAsync<T>(string path, object body, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync(path, body, Json, cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new FinanceApiException((int)response.StatusCode, body);
        }

        if (typeof(T) == typeof(object))
        {
            return (T)(object)body;
        }

        return JsonSerializer.Deserialize<T>(body, Json)
            ?? throw new FinanceApiException((int)response.StatusCode, "Empty response.");
    }
}
