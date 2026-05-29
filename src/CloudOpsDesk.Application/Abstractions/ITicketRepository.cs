using CloudOpsDesk.Application.Tickets;
using CloudOpsDesk.Application.Common;
using CloudOpsDesk.Domain.Entities;

namespace CloudOpsDesk.Application.Abstractions;

public interface ITicketRepository
{
    void Add(ServiceTicket ticket);
    Task<ServiceTicket?> GetAsync(Guid tenantId, Guid ticketId, CancellationToken cancellationToken);
    Task<ServiceTicket?> GetByIdempotencyKeyAsync(Guid tenantId, string idempotencyKey, CancellationToken cancellationToken);
    Task<PagedResult<ServiceTicket>> SearchAsync(TicketSearchFilter filter, CancellationToken cancellationToken);
}
