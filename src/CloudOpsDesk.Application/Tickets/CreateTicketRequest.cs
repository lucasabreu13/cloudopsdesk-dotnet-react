using CloudOpsDesk.Domain.Enums;

namespace CloudOpsDesk.Application.Tickets;

public sealed record CreateTicketRequest(
    string Title,
    string Description,
    TicketPriority Priority,
    TicketSource Source,
    string RequesterEmail,
    DateTimeOffset? DueAt,
    string? IdempotencyKey = null);
