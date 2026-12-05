namespace FinanceApp.Reporting.Adapters;

internal static class ReportMonths
{
    public static IReadOnlyList<string> Between(DateOnly from, DateOnly to)
    {
        var months = new List<string>();
        var cursor = new DateOnly(from.Year, from.Month, 1);
        var end = new DateOnly(to.Year, to.Month, 1);
        while (cursor <= end)
        {
            months.Add(cursor.ToString("yyyy-MM"));
            cursor = cursor.AddMonths(1);
        }

        return months;
    }

    public static string Of(DateOnly date) => date.ToString("yyyy-MM");
}
