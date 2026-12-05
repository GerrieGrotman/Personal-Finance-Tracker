namespace FinanceApp.Host.Desktop;

public interface IStatementParser
{
    Task<string> ParseAsync(string filePath, CancellationToken cancellationToken);
}

public interface ISlipOcr
{
    Task<string> ReadAsync(string filePath, CancellationToken cancellationToken);
}

public interface IStatementPoster
{
    Task PostAsync(string idempotencyKey, string body, CancellationToken cancellationToken);
}

public interface ITray
{
    void Show(string title);
}

public interface IOutboxDrain
{
    Task DrainAsync(CancellationToken cancellationToken);
}
