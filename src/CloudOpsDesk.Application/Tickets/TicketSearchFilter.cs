using CloudOpsDesk.Domain.Enums;

namespace CloudOpsDesk.Application.Tickets;

public sealed record TicketSearchFilter(
    Guid TenantId,
    string? Query = null,
    TicketStatus? Status = null,
    TicketPriority? Priority = null,
    string? AssignedTo = null,
    int Take = 50);
