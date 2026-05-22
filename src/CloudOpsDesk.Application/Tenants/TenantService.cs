using CloudOpsDesk.Application.Abstractions;

namespace CloudOpsDesk.Application.Tenants;

public sealed class TenantService(ITenantRepository tenants)
{
    public async Task<IReadOnlyList<TenantResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var result = await tenants.ListAsync(cancellationToken);

        return result
            .OrderBy(tenant => tenant.Name)
            .Select(tenant => new TenantResponse(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive))
            .ToList();
    }
}
