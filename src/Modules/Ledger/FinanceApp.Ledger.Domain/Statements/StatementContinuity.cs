namespace FinanceApp.Ledger.Domain.Statements;

internal sealed record StatementFacts(
    int? Number,
    DateOnly ClosingDate,
    decimal? OpeningBalance,
    decimal ClosingBalance);

internal sealed record StatementGap(string Notice);

internal static class StatementContinuity
{
    public static IReadOnlyList<StatementGap> Find(IReadOnlyList<StatementFacts> statements)
    {
        var ordered = statements
            .OrderBy(item => item.Number ?? int.MaxValue)
            .ThenBy(item => item.ClosingDate)
            .ToArray();
        var gaps = new List<StatementGap>();
        for (var index = 1; index < ordered.Length; index++)
        {
            var previous = ordered[index - 1];
            var next = ordered[index];
            if (previous.Number is int from && next.Number is int to && to > from + 1)
            {
                var start = from + 1;
                var end = to - 1;
                gaps.Add(new StatementGap(start == end ? $"Missing statements: {start}" : $"Missing statements: {start}–{end}"));
            }
            else if (previous.OpeningBalance is not null || next.OpeningBalance is not null)
            {
                if (next.OpeningBalance is decimal opening && previous.ClosingBalance != opening)
                {
                    gaps.Add(new StatementGap(Label(previous, next)));
                }
            }
            else if (previous.Number is null && next.Number is null && next.ClosingDate > previous.ClosingDate.AddDays(40))
            {
                gaps.Add(new StatementGap(Label(previous, next)));
            }
        }

        return gaps;
    }

    public static StatementFacts? Earliest(IReadOnlyList<StatementFacts> statements) =>
        statements
            .OrderBy(item => item.Number ?? int.MaxValue)
            .ThenBy(item => item.ClosingDate)
            .FirstOrDefault();

    private static string Label(StatementFacts previous, StatementFacts next) =>
        previous.Number is int from && next.Number is int to
            ? $"Gap between statement {from} and {to}"
            : $"Gap between {previous.ClosingDate:yyyy-MM-dd} and {next.ClosingDate:yyyy-MM-dd}";
}
