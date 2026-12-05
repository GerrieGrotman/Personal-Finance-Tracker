namespace Canaries.VictimDomain
{
    public sealed class Secret
    {
    }
}

namespace Canaries.BadModule
{
    public sealed class Thief
    {
        public VictimDomain.Secret Stolen { get; } = new();
    }
}
