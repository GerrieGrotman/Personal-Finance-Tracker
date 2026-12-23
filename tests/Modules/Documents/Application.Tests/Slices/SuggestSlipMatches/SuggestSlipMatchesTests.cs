using FinanceApp.Documents.Domain.Slips;
using Xunit;

namespace FinanceApp.Documents.Application.Tests.Slices.SuggestSlipMatches;

public class SuggestSlipMatchesTests
{
    [Fact]
    public void A_candidate_needs_the_same_amount_a_nearby_date_and_the_merchant()
    {
        var rows = new[]
        {
            new SlipMatchRow(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), new DateOnly(2026, 12, 2), "Corner Grocer", -30m, "1001"),
            new SlipMatchRow(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), new DateOnly(2026, 12, 2), "Other shop", -12m, "1001")
        };

        var found = SlipMatch.Suggest(30m, new DateOnly(2026, 12, 1), "Corner Grocer", "1001", rows);

        Assert.Single(found);
        Assert.Equal("Corner Grocer", found[0].Description);
        Assert.False(SlipMatch.Ambiguous(found));
    }

    [Fact]
    public void Two_same_amount_rows_are_ambiguous_and_are_not_treated_as_one_match()
    {
        var rows = new[]
        {
            new SlipMatchRow(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), new DateOnly(2026, 12, 1), "Corner Grocer", -30m, "1001"),
            new SlipMatchRow(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), new DateOnly(2026, 12, 2), "Corner Grocer", -30m, "1001")
        };

        var found = SlipMatch.Suggest(30m, new DateOnly(2026, 12, 1), "Corner Grocer", "1001", rows);

        Assert.Equal(2, found.Count);
        Assert.True(SlipMatch.Ambiguous(found));
    }

    [Fact]
    public void A_different_card_last_four_is_not_suggested()
    {
        var rows = new[]
        {
            new SlipMatchRow(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), new DateOnly(2026, 12, 1), "Corner Grocer", -30m, "2002")
        };

        var found = SlipMatch.Suggest(30m, new DateOnly(2026, 12, 1), "Corner Grocer", "1001", rows);

        Assert.Empty(found);
    }
}
