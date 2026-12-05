using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Application.Slices.ListTransactions;

[RequiresRight(Right.View)]
internal sealed record ListTransactionsQuery(Guid? AccountId, DateOnly? From, DateOnly? To, string? Text)
    : IQuery<IReadOnlyList<TransactionListItemDto>>;
