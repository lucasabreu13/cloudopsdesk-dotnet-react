using CloudOpsDesk.Application.Abstractions;
using CloudOpsDesk.Application.Tickets;
using CloudOpsDesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CloudOpsDesk.Infrastructure.Persistence.Repositories;

public sealed class TicketRepository(CloudOpsDeskDbContext dbContext) : ITicketRepository
{
    public void Add(ServiceTicket ticket) => dbContext.ServiceTickets.Add(ticket);

    public Task<ServiceTicket?> GetAsync(Guid tenantId, Guid ticketId, CancellationToken cancellationToken)
    {
        return dbContext.ServiceTickets
            .Include(ticket => ticket.Timeline)
            .AsTracking()
            .FirstOrDefaultAsync(ticket => ticket.TenantId == tenantId && ticket.Id == ticketId, cancellationToken);
    }

    public Task<ServiceTicket?> GetByIdempotencyKeyAsync(Guid tenantId, string idempotencyKey, CancellationToken cancellationToken)
    {
        return dbContext.ServiceTickets
            .Include(ticket => ticket.Timeline)
            .AsTracking()
            .FirstOrDefaultAsync(ticket =>
                ticket.TenantId == tenantId
                && ticket.IdempotencyKey == idempotencyKey,
                cancellationToken);
    }

    public async Task<IReadOnlyList<ServiceTicket>> SearchAsync(TicketSearchFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.ServiceTickets
            .Include(ticket => ticket.Timeline)
            .Where(ticket => ticket.TenantId == filter.TenantId);

        if (filter.Status.HasValue)
        {
            query = query.Where(ticket => ticket.Status == filter.Status.Value);
        }

        if (filter.Priority.HasValue)
        {
            query = query.Where(ticket => ticket.Priority == filter.Priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.AssignedTo))
        {
            query = query.Where(ticket => ticket.AssignedTo == filter.AssignedTo);
        }

        if (!string.IsNullOrWhiteSpace(filter.Query))
        {
            var pattern = $"%{filter.Query.Trim()}%";
            query = query.Where(ticket =>
                EF.Functions.Like(ticket.Title, pattern)
                || EF.Functions.Like(ticket.Description, pattern)
                || EF.Functions.Like(ticket.RequesterEmail, pattern));
        }

        return await query
            .OrderByDescending(ticket => ticket.UpdatedAt)
            .Take(Math.Clamp(filter.Take, 1, 200))
            .ToListAsync(cancellationToken);
    }
}
