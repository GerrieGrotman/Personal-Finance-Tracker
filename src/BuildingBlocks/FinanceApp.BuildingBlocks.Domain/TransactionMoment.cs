namespace FinanceApp.BuildingBlocks.Domain;

public enum TimeSource
{
    Unknown = 0,
    Statement = 1,
    SlipOcr = 2,
    Email = 3,
    Manual = 4
}

/// <summary>
/// A calendar date, an optional time, and where the time came from.
/// An unknown time is null. It is never stored as 00:00.
/// </summary>
public readonly record struct TransactionMoment
{
    public DateOnly Date { get; }

    public TimeOnly? Time { get; }

    public TimeSource Source { get; }

    private TransactionMoment(DateOnly date, TimeOnly? time, TimeSource source)
    {
        Date = date;
        Time = time;
        Source = source;
    }

    public static TransactionMoment OnDate(DateOnly date, TimeSource source)
    {
        var resolved = source == TimeSource.Unknown ? TimeSource.Statement : source;
        return new TransactionMoment(date, null, resolved);
    }

    public static TransactionMoment Create(DateOnly date, TimeOnly? time, TimeSource source)
    {
        if (source == TimeSource.Unknown || time is null)
        {
            return new TransactionMoment(date, null, source);
        }

        return new TransactionMoment(date, time, source);
    }
}
