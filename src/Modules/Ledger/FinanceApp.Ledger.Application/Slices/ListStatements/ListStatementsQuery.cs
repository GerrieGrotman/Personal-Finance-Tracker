using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Application.Slices.ListStatements;

[RequiresRight(Right.View)]
internal sealed record ListStatementsQuery(Guid? AccountId) : IQuery<IReadOnlyList<StatementListItemDto>>;
