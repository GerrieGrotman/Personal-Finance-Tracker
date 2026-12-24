namespace FinanceApp.Mcp;

public sealed record McpHttpResult(int Status, string? Body, string ContentType = "application/json");
