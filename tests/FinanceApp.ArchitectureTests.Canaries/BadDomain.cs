using Microsoft.Data.SqlClient;

namespace Canaries.BadDomain;

/// <summary>Deliberate AT-01 violation: a domain-like type that opens SQL.</summary>
public static class DomainThatUsesSql
{
    public static SqlConnection Open() => new("Server=localhost;");
}
