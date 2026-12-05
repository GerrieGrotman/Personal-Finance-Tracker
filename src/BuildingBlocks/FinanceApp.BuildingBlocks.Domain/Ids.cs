namespace FinanceApp.BuildingBlocks.Domain;

public readonly record struct UserId(Guid Value)
{
    public static readonly UserId Empty = new(Guid.Empty);
}

public readonly record struct CategoryId(Guid Value)
{
    public static readonly CategoryId Empty = new(Guid.Empty);
}

public readonly record struct AccountId(Guid Value)
{
    public static readonly AccountId Empty = new(Guid.Empty);
}
