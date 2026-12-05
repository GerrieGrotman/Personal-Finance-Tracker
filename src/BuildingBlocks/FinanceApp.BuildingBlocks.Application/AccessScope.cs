using System.Linq.Expressions;
using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.BuildingBlocks.Application;

public enum AccountAccessLevel
{
    None = 0,
    Totals = 1,
    Transactions = 2
}

/// <summary>
/// What the current user may see. Account grants do not widen because <see cref="IsAppOwner"/> is true.
/// The app Owner does not see another user's unshared accounts (ADR-0014, decided 2026-12-05).
/// </summary>
public sealed class AccessScope
{
    private AccessScope(
        UserId userId,
        bool isAppOwner,
        IReadOnlySet<Right> rights,
        IReadOnlySet<Guid> categories,
        IReadOnlyDictionary<Guid, AccountAccessLevel> accountGrants,
        bool seesAllCategories)
    {
        UserId = userId;
        IsAppOwner = isAppOwner;
        Rights = rights;
        ViewableCategories = categories;
        AccountGrants = accountGrants;
        SeesAllCategories = seesAllCategories;
    }

    public UserId UserId { get; }

    public bool IsAppOwner { get; }

    public IReadOnlySet<Right> Rights { get; }

    public IReadOnlySet<Guid> ViewableCategories { get; }

    /// <summary>True only when the stored role is Owner. The request flag does not set this.</summary>
    public bool SeesAllCategories { get; }

    public IReadOnlyDictionary<Guid, AccountAccessLevel> AccountGrants { get; }

    public bool Has(Right right) => Rights.Contains(right);

    public static AccessScope ForUser(UserId userId, bool isAppOwner) =>
        Create(userId, isAppOwner, [Right.View], [], new Dictionary<Guid, AccountAccessLevel>());

    public static AccessScope Create(
        UserId userId,
        bool isAppOwner,
        IEnumerable<Right> rights,
        IEnumerable<Guid>? categories,
        IReadOnlyDictionary<Guid, AccountAccessLevel>? accountGrants,
        bool seesAllCategories = false) =>
        new(
            userId,
            isAppOwner,
            rights.ToHashSet(),
            (categories ?? []).ToHashSet(),
            accountGrants ?? new Dictionary<Guid, AccountAccessLevel>(),
            seesAllCategories);

    public IQueryable<T> ApplyCategories<T>(IQueryable<T> query, Expression<Func<T, Guid?>> categoryColumn)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(categoryColumn);
        if (SeesAllCategories)
        {
            return query;
        }

        var allowed = ViewableCategories.ToArray();
        var parameter = categoryColumn.Parameters[0];
        var category = categoryColumn.Body;
        var isNull = Expression.Equal(category, Expression.Constant(null, typeof(Guid?)));
        var contains = Expression.Call(
            typeof(Enumerable),
            nameof(Enumerable.Contains),
            [typeof(Guid)],
            Expression.Constant(allowed),
            Expression.Property(category, nameof(Nullable<Guid>.Value)));
        var hasValue = Expression.Property(category, nameof(Nullable<Guid>.HasValue));
        var allowedValue = Expression.AndAlso(hasValue, contains);
        var predicate = Expression.Lambda<Func<T, bool>>(Expression.OrElse(isNull, allowedValue), parameter);
        return query.Where(predicate);
    }

    public IQueryable<T> ApplyTo<T>(
        IQueryable<T> query,
        Expression<Func<T, Guid>> accountColumn,
        Expression<Func<T, Guid>> ownerColumn,
        AccountAccessLevel minimum = AccountAccessLevel.Totals)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(accountColumn);
        ArgumentNullException.ThrowIfNull(ownerColumn);

        var shared = AccountGrants
            .Where(pair => pair.Value >= minimum)
            .Select(pair => pair.Key)
            .ToArray();

        var parameter = accountColumn.Parameters[0];
        var owner = new ParameterSwap(ownerColumn.Parameters[0], parameter).Visit(ownerColumn.Body)!;
        var account = new ParameterSwap(accountColumn.Parameters[0], parameter).Visit(accountColumn.Body)!;
        var ownedByUser = Expression.Equal(owner, Expression.Constant(UserId.Value));
        var sharedAccount = Expression.Call(
            typeof(Enumerable),
            nameof(Enumerable.Contains),
            [typeof(Guid)],
            Expression.Constant(shared),
            account);
        var predicate = Expression.Lambda<Func<T, bool>>(Expression.OrElse(ownedByUser, sharedAccount), parameter);
        return query.Where(predicate);
    }

    private sealed class ParameterSwap(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) =>
            node == from ? to : base.VisitParameter(node);
    }
}
