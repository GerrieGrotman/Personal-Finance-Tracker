using FinanceApp.Ledger.Domain.Statements;

namespace FinanceApp.Ledger.Domain.Tests;

public class StatementContinuityTests
{
    [Fact]
    public void Statements_ten_and_twenty_report_the_missing_range()
    {
        var gaps = StatementContinuity.Find(
        [
            new StatementFacts(20, new DateOnly(2026, 10, 31), 1800m, 1500m),
            new StatementFacts(10, new DateOnly(2026, 3, 31), 2000m, 2100m)
        ]);

        Assert.Contains(gaps, gap => gap.Notice == "Missing statements: 11–19");
        Assert.Equal(10, StatementContinuity.Earliest(
        [
            new StatementFacts(20, new DateOnly(2026, 10, 31), 1800m, 1500m),
            new StatementFacts(10, new DateOnly(2026, 3, 31), 2000m, 2100m)
        ])!.Number);
    }

    [Fact]
    public void Importing_the_missing_statements_clears_the_gap()
    {
        var statements = Enumerable.Range(10, 11)
            .Select(number => new StatementFacts(number, new DateOnly(2026, 3, 1).AddMonths(number - 10), 2000m, 2000m))
            .ToArray();

        Assert.Empty(StatementContinuity.Find(statements));
    }
}
