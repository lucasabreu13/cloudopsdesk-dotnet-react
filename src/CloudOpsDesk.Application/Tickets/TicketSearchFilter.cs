using CloudOpsDesk.Domain.Enums;

namespace CloudOpsDesk.Application.Tickets;

public sealed record TicketSearchFilter(
    Guid TenantId,
    string? Query = null,
    TicketStatus? Status = null,
    TicketPriority? Priority = null,
    string? AssignedTo = null,
    int Page = 1,
    int PageSize = 50,
    string SortBy = "updatedAt",
    string SortDirection = "desc");
