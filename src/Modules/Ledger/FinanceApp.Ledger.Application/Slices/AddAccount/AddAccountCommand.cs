using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Ledger.Application.Slices.AddAccount;

[RequiresRight(Right.ManageAccounts)]
internal sealed record AddAccountCommand(
    string DisplayName,
    string Institution,
    string Type,
    string MaskedNumber,
    decimal? OpeningBalance,
    DateOnly? OpeningDate) : ICommand<AddAccountResult>;

internal sealed record AddAccountResult(Guid AccountId);
