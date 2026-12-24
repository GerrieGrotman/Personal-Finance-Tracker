using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Domain.Tests;

public class AllocationSplitTests
{
    private static readonly Guid Improvements = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid Wages = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public void Percentages_convert_to_cents_and_the_rounding_cent_goes_to_the_largest_share()
    {
        var split = AllocationSplit.Resolve(-10.00m,
        [
            new SplitDraft(Improvements, 0, 33.33m, "Laid a path", null),
            new SplitDraft(Wages, 0, 33.33m, "Site tidy", null),
            new SplitDraft(Wages, 0, 33.34m, "General upkeep", null)
        ]);

        Assert.True(split.IsSuccess);
        Assert.Equal(-10.00m, split.Value.Sum(line => line.Amount));
        Assert.Equal(-3.33m, split.Value[0].Amount);
        Assert.Equal(-3.33m, split.Value[1].Amount);
        Assert.Equal(-3.34m, split.Value[2].Amount);
        Assert.Equal("Laid a path", split.Value[0].Note);
    }

    [Fact]
    public void A_partial_split_puts_the_remainder_on_Unallocated()
    {
        var split = AllocationSplit.Resolve(-100.00m,
        [
            new SplitDraft(Improvements, 0, 40.00m, "Built a wall", null)
        ]);

        Assert.True(split.IsSuccess);
        Assert.Equal(2, split.Value.Count);
        Assert.Equal(-40.00m, split.Value[0].Amount);
        Assert.Equal(40.00m, split.Value[0].Percentage);
        Assert.Equal(AllocationSplit.UnallocatedId, split.Value[1].AccountId);
        Assert.Equal(-60.00m, split.Value[1].Amount);
        Assert.Equal(60.00m, split.Value[1].Percentage);
        Assert.Equal(60.00m, AllocationSplit.RemainingPercent(-100.00m, split.Value));
    }

    [Fact]
    public void Percentages_over_one_hundred_are_rejected()
    {
        var split = AllocationSplit.Resolve(-50.00m,
        [
            new SplitDraft(Improvements, 0, 60.00m, null, null),
            new SplitDraft(Wages, 0, 50.00m, null, null)
        ]);

        Assert.Equal(AllocationSplit.PercentOver, split.Error);
    }

    [Fact]
    public void A_full_percentage_split_leaves_nothing_unallocated()
    {
        var split = AllocationSplit.Resolve(-80.00m,
        [
            new SplitDraft(Improvements, 0, 40.00m, "Roof repair", null),
            new SplitDraft(Wages, 0, 60.00m, "Farm maintenance", null)
        ]);

        Assert.True(split.IsSuccess);
        Assert.DoesNotContain(split.Value, line => line.AccountId == AllocationSplit.UnallocatedId);
        Assert.Equal(0.00m, AllocationSplit.RemainingPercent(-80.00m, split.Value));
        Assert.Equal("Farm maintenance", split.Value[1].Note);
    }
}
