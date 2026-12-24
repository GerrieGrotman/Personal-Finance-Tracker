using FinanceApp.Documents.Domain.Slips;

namespace FinanceApp.Documents.Application.Ports;

internal sealed record SlipMatchSource(
    Guid SlipId,
    Guid OwnerId,
    string Supplier,
    DateOnly CapturedOn,
    decimal Total,
    bool Cash,
    bool Linked,
    string? CardLast4);

internal interface ISlipStore
{
    Task AddAsync(Slip slip, CancellationToken cancellationToken);

    Task<Slip?> GetAsync(Guid slipId, CancellationToken cancellationToken);

    Task SaveAsync(Slip slip, CancellationToken cancellationToken);

    Task<IReadOnlyList<Slip>> ListAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<SlipMatchSource?> ReadMatchSourceAsync(Guid slipId, CancellationToken cancellationToken);

    Task<Slip?> FindByFileHashAsync(Guid ownerId, string fileHash, CancellationToken cancellationToken);

    Task<Slip?> FindByContentKeyAsync(Guid ownerId, string contentKey, CancellationToken cancellationToken);

    Task<IReadOnlyList<Slip>> FindCandidatesAsync(Guid ownerId, decimal total, DateOnly capturedOn, CancellationToken cancellationToken);

    Task<IReadOnlyList<Slip>> ListUnmatchedAsync(CancellationToken cancellationToken);

    Task CommitAsync(CancellationToken cancellationToken);
}
