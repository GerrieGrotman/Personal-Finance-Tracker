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
        IReadOnlyDictionary<Guid, AccountAccessLevel> accountGrants)
    {
        UserId = userId;
        IsAppOwner = isAppOwner;
        Rights = rights;
        ViewableCategories = categories;
        AccountGrants = accountGrants;
    }

    public UserId UserId { get; }

    public bool IsAppOwner { get; }

    public IReadOnlySet<Right> Rights { get; }

    public IReadOnlySet<Guid> ViewableCategories { get; }

    public IReadOnlyDictionary<Guid, AccountAccessLevel> AccountGrants { get; }

    public bool Has(Right right) => Rights.Contains(right);

    public static AccessScope ForUser(UserId userId, bool isAppOwner) =>
        new(
            userId,
            isAppOwner,
            new HashSet<Right> { Right.Upload, Right.View, Right.EditCategory, Right.ManageAccounts },
            new HashSet<Guid>(),
            new Dictionary<Guid, AccountAccessLevel>());

    public static AccessScope Create(
        UserId userId,
        bool isAppOwner,
        IEnumerable<Right> rights,
        IEnumerable<Guid>? categories,
        IReadOnlyDictionary<Guid, AccountAccessLevel>? accountGrants) =>
        new(
            userId,
            isAppOwner,
            rights.ToHashSet(),
            (categories ?? []).ToHashSet(),
            accountGrants ?? new Dictionary<Guid, AccountAccessLevel>());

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
