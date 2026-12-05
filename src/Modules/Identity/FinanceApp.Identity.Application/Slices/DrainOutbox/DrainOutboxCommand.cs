using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Identity.Application.Slices.DrainOutbox;

internal sealed record DrainOutboxCommand : ICommand<DrainOutboxResult>
{
    public static readonly DrainOutboxCommand Instance = new();
}

internal sealed record DrainOutboxResult(int Drained);
