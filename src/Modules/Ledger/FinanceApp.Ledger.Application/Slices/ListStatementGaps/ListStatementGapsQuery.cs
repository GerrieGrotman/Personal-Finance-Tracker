using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Application.Slices.ListStatementGaps;

[RequiresRight(Right.View)]
internal sealed record ListStatementGapsQuery(Guid? AccountId) : IQuery<IReadOnlyList<StatementGapDto>>;
