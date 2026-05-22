using CloudOpsDesk.Domain.Enums;

namespace CloudOpsDesk.Application.Tickets;

public sealed record TicketResponse(
    Guid Id,
    Guid TenantId,
    string Title,
    string Description,
    TicketPriority Priority,
    TicketStatus Status,
    TicketSource Source,
    string RequesterEmail,
    string? AssignedTo,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? DueAt,
    DateTimeOffset? ResolvedAt,
    IReadOnlyList<TicketTimelineResponse> Timeline);

public sealed record TicketTimelineResponse(
    string Action,
    string Actor,
    string Note,
    DateTimeOffset CreatedAt);
