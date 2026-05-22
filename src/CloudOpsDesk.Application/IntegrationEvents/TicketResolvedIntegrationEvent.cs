namespace CloudOpsDesk.Application.IntegrationEvents;

public sealed record TicketResolvedIntegrationEvent(
    Guid TicketId,
    Guid TenantId,
    string ResolvedBy,
    TimeSpan LeadTime,
    DateTimeOffset ResolvedAt);
