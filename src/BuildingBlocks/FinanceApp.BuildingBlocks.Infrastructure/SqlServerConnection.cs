namespace FinanceApp.BuildingBlocks.Infrastructure;

/// <summary>
/// Prepares an Azure SQL connection string for a serverless database that pauses when idle.
/// A paused database can take 30 to 60 seconds to resume, so the connect timeout is raised to 60 seconds
/// unless the connection string already sets one.
/// </summary>
public static class SqlServerConnection
{
    public const int ResumeConnectTimeoutSeconds = 60;

    public static string Prepare(string connectionString)
    {
        foreach (var part in connectionString.Split(';'))
        {
            var key = part.Split('=', 2)[0].Trim();
            if (key.Equals("Connect Timeout", StringComparison.OrdinalIgnoreCase)
                || key.Equals("Connection Timeout", StringComparison.OrdinalIgnoreCase)
                || key.Equals("Timeout", StringComparison.OrdinalIgnoreCase))
            {
                return connectionString;
            }
        }

        var trimmed = connectionString.TrimEnd();
        if (trimmed.Length > 0 && !trimmed.EndsWith(';'))
        {
            trimmed += ";";
        }

        return trimmed + "Connect Timeout=" + ResumeConnectTimeoutSeconds + ";";
    }
}
