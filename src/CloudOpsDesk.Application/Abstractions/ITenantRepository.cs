using CloudOpsDesk.Domain.Entities;

namespace CloudOpsDesk.Application.Abstractions;

public interface ITenantRepository
{
    Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken);
    Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken);
    void Add(Tenant tenant);
}
