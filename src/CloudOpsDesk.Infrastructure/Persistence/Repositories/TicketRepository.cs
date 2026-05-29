using CloudOpsDesk.Application.Abstractions;
using CloudOpsDesk.Application.Common;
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

    public async Task<PagedResult<ServiceTicket>> SearchAsync(TicketSearchFilter filter, CancellationToken cancellationToken)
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

        var page = Math.Max(filter.Page, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var totalCount = await query.CountAsync(cancellationToken);

        var tickets = await ApplySorting(query, filter.SortBy, filter.SortDirection)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ServiceTicket>(tickets, page, pageSize, totalCount);
    }

    private static IQueryable<ServiceTicket> ApplySorting(IQueryable<ServiceTicket> query, string sortBy, string sortDirection)
    {
        var descending = !string.Equals(sortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        return sortBy.Trim().ToLowerInvariant() switch
        {
            "createdat" => descending
                ? query.OrderByDescending(ticket => ticket.CreatedAt)
                : query.OrderBy(ticket => ticket.CreatedAt),
            "dueat" => descending
                ? query.OrderByDescending(ticket => ticket.DueAt)
                : query.OrderBy(ticket => ticket.DueAt),
            "priority" => descending
                ? query.OrderByDescending(ticket => ticket.Priority)
                : query.OrderBy(ticket => ticket.Priority),
            "status" => descending
                ? query.OrderByDescending(ticket => ticket.Status)
                : query.OrderBy(ticket => ticket.Status),
            "title" => descending
                ? query.OrderByDescending(ticket => ticket.Title)
                : query.OrderBy(ticket => ticket.Title),
            _ => descending
                ? query.OrderByDescending(ticket => ticket.UpdatedAt)
                : query.OrderBy(ticket => ticket.UpdatedAt)
        };
    }
}
