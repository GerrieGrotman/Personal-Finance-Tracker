using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Ports;

internal interface IAllowList
{
    Task AddAsync(AllowListEntry entry, CancellationToken cancellationToken);

    Task<AllowListEntry?> FindBySubjectAsync(string subject, CancellationToken cancellationToken);

    Task<AllowListEntry?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<AllowListEntry?> FindOwnerAsync(CancellationToken cancellationToken);

    Task SaveAsync(AllowListEntry entry, CancellationToken cancellationToken);

    Task CommitAsync(CancellationToken cancellationToken);
}

internal interface IIdTokenValidator
{
    Task<string?> SubjectAsync(string token, CancellationToken cancellationToken);
}
