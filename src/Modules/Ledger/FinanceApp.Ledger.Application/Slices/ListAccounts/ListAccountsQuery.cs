using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Application.Slices.ListAccounts;

[RequiresRight(Right.View)]
internal sealed record ListAccountsQuery(string? DisplayNameContains) : IQuery<IReadOnlyList<AccountListItemDto>>;
