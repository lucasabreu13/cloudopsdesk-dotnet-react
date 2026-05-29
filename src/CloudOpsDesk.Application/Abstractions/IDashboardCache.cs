using CloudOpsDesk.Application.Tickets;

namespace CloudOpsDesk.Application.Abstractions;

public interface IDashboardCache
{
    Task<DashboardResponse?> GetAsync(string tenantSlug, CancellationToken cancellationToken);
    Task SetAsync(string tenantSlug, DashboardResponse dashboard, CancellationToken cancellationToken);
    Task RemoveAsync(string tenantSlug, CancellationToken cancellationToken);
}
