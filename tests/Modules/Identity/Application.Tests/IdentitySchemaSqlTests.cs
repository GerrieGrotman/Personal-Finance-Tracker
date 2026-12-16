using FinanceApp.Identity.Adapters.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Identity.Application.Tests;

public class IdentitySchemaSqlTests
{
    [Fact]
    public void Ef_quotes_the_reserved_identity_schema()
    {
        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseSqlServer("Server=tcp:example.database.windows.net;Database=ledger;Authentication=Active Directory Default;Encrypt=True;")
            .Options;
        using var db = new IdentityDbContext(options);
        var allowList = db.Entries.ToQueryString();
        var grants = db.Grants.ToQueryString();
        Assert.Contains("[identity].[AllowList]", allowList, StringComparison.Ordinal);
        Assert.Contains("[identity].[CategoryGrants]", grants, StringComparison.Ordinal);
        Assert.DoesNotContain(" identity.AllowList", allowList, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(" identity.CategoryGrants", grants, StringComparison.OrdinalIgnoreCase);
    }
}
