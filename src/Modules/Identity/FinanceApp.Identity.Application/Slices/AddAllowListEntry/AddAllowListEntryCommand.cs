using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Identity.Application.Slices.AddAllowListEntry;

[RequiresRight(Right.ManageAccounts)]
internal sealed record AddAllowListEntryCommand(string Subject, string Role) : ICommand<AddAllowListEntryResult>;

internal sealed record AddAllowListEntryResult(Guid EntryId);
