using CloudOpsDesk.Application.Tickets;
using CloudOpsDesk.Domain.Entities;

namespace CloudOpsDesk.Application.Abstractions;

public interface ITicketRepository
{
    void Add(ServiceTicket ticket);
    Task<ServiceTicket?> GetAsync(Guid tenantId, Guid ticketId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ServiceTicket>> SearchAsync(TicketSearchFilter filter, CancellationToken cancellationToken);
}
