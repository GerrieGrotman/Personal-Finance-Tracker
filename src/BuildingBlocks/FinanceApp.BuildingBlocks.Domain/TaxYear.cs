namespace FinanceApp.BuildingBlocks.Domain;

/// <summary>
/// South African tax year: 1 March through the end of February, labelled by the ending year.
/// 1 March 2026 through 28 February 2027 is tax year 2027.
/// </summary>
public readonly record struct TaxYear
{
    public int EndingYear { get; }

    public TaxYear(int endingYear)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(endingYear, 1900);

        EndingYear = endingYear;
    }

    public DateOnly Start => new(EndingYear - 1, 3, 1);

    public DateOnly End => new DateOnly(EndingYear, 3, 1).AddDays(-1);

    public static TaxYear Of(DateOnly date)
    {
        var ending = date.Month >= 3 ? date.Year + 1 : date.Year;
        return new TaxYear(ending);
    }

    public bool Contains(DateOnly date) => date >= Start && date <= End;

    public override string ToString() => $"TaxYear {EndingYear}";
}
