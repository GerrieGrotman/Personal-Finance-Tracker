using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Application.Slices.GetTransaction;

[RequiresRight(Right.View)]
internal sealed record GetTransactionQuery(Guid TransactionId) : IQuery<TransactionDetailDto?>;
