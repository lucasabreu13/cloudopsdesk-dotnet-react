using CloudOpsDesk.Domain.Enums;

namespace CloudOpsDesk.Application.IntegrationEvents;

public sealed record TicketOpenedIntegrationEvent(
    Guid TicketId,
    Guid TenantId,
    string Title,
    TicketPriority Priority,
    string RequesterEmail,
    DateTimeOffset CreatedAt);
