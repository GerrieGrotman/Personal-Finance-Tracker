using FinanceApp.Identity.Domain.Access;

namespace FinanceApp.Identity.Application.Ports;

internal interface IFirstOwnerBootstrap
{
    Task<AllowListEntry?> TryAdmitAsync(string subject, CancellationToken cancellationToken);
}
