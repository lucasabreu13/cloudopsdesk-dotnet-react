using CloudOpsDesk.Application.Abstractions;
using CloudOpsDesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CloudOpsDesk.Infrastructure.Persistence.Repositories;

public sealed class TenantRepository(CloudOpsDeskDbContext dbContext) : ITenantRepository
{
    public Task<Tenant?> GetBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();

        return dbContext.Tenants
            .AsTracking()
            .FirstOrDefaultAsync(tenant => tenant.Slug == normalizedSlug, cancellationToken);
    }

    public async Task<IReadOnlyList<Tenant>> ListAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Tenants
            .AsNoTracking()
            .OrderBy(tenant => tenant.Name)
            .ToListAsync(cancellationToken);
    }

    public void Add(Tenant tenant) => dbContext.Tenants.Add(tenant);
}
