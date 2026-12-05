using FinanceApp.BuildingBlocks.Infrastructure.Messaging.Dispatch;

namespace Canaries.Adapters;

public sealed class Sneaky
{
    public IEventDispatcher? Dispatcher { get; }
}
