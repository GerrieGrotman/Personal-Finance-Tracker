using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.BuildingBlocks.Domain.Tests;

public class SharedKernelTests
{
    [Fact]
    public void Money_rounds_half_away_from_zero_to_two_decimal_places()
    {
        Assert.Equal(1.01m, Money.Of(1.005m).Amount);
        Assert.Equal(1.00m, Money.Of(1.004m).Amount);
        Assert.Equal(-1.01m, Money.Of(-1.005m).Amount);
        Assert.Equal("ZAR", Money.Currency);
    }

    [Fact]
    public void Money_keeps_a_negative_debit()
    {
        Assert.Equal(-6_000.00m, Money.Of(-6000m).Amount);
        Assert.Equal(2_000.50m, Money.Of(2000.5m).Amount);
    }

    [Fact]
    public void Unknown_time_is_blank_and_not_midnight()
    {
        var moment = TransactionMoment.Create(
            new DateOnly(2026, 10, 15),
            new TimeOnly(0, 0),
            TimeSource.Unknown);

        Assert.Null(moment.Time);
        Assert.Equal(TimeSource.Unknown, moment.Source);
        Assert.Equal(new DateOnly(2026, 10, 15), moment.Date);
    }

    [Fact]
    public void A_known_time_is_kept()
    {
        var moment = TransactionMoment.Create(
            new DateOnly(2026, 10, 15),
            new TimeOnly(14, 30),
            TimeSource.SlipOcr);

        Assert.Equal(new TimeOnly(14, 30), moment.Time);
        Assert.Equal(TimeSource.SlipOcr, moment.Source);
    }

    [Fact]
    public void A_statement_date_without_a_time_stays_blank()
    {
        var moment = TransactionMoment.OnDate(new DateOnly(2026, 10, 15), TimeSource.Statement);

        Assert.Null(moment.Time);
        Assert.Equal(TimeSource.Statement, moment.Source);
    }

    [Fact]
    public void Tax_year_starts_on_1_March_and_is_labelled_by_the_ending_year()
    {
        var year = TaxYear.Of(new DateOnly(2026, 3, 1));

        Assert.Equal(2027, year.EndingYear);
        Assert.Equal(new DateOnly(2026, 3, 1), year.Start);
        Assert.Equal(new DateOnly(2027, 2, 28), year.End);
        Assert.True(year.Contains(new DateOnly(2027, 2, 28)));
        Assert.False(year.Contains(new DateOnly(2026, 2, 28)));
        Assert.Equal(2026, TaxYear.Of(new DateOnly(2026, 2, 28)).EndingYear);
    }

    [Fact]
    public void Tax_year_covers_a_leap_day_at_the_end_of_February()
    {
        var year = new TaxYear(2028);

        Assert.Equal(new DateOnly(2028, 2, 29), year.End);
        Assert.True(year.Contains(new DateOnly(2028, 2, 29)));
    }
}
