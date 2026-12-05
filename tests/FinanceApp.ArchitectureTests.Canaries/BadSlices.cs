namespace Canaries.Application.Slices.SliceB
{
    public sealed class B
    {
    }
}

namespace Canaries.Application.Slices.SliceA
{
    public sealed class A
    {
        public SliceB.B Other { get; } = new();
    }
}

namespace Canaries.Application
{
    public sealed class RenameCommandHandler
    {
    }
}

namespace Canaries.Queries
{
    public sealed class ListThingsQueryHandler
    {
    }
}
