namespace Canaries.Fixtures;

internal static class ListTransactionsQueryHandler
{
    public static void Handle()
    {
        var scope = new object();
        var query = new object();
        _ = scope;
        _ = query;
        const string Call = "scope.ApplyTo(query, categoryColumn: \"d.CategoryId\");";
        _ = Call;
    }
}
