using FinanceApp.Documents.Domain.Slips;

namespace FinanceApp.Documents.Application.Ports;

internal interface ISlipStore
{
    Task AddAsync(Slip slip, CancellationToken cancellationToken);

    Task<Slip?> GetAsync(Guid slipId, CancellationToken cancellationToken);

    Task SaveAsync(Slip slip, CancellationToken cancellationToken);

    Task<IReadOnlyList<Slip>> ListAsync(Guid ownerId, CancellationToken cancellationToken);

    Task CommitAsync(CancellationToken cancellationToken);
}
