namespace CloudOpsDesk.Domain.Entities;

public sealed class TicketTimelineEntry
{
    private TicketTimelineEntry()
    {
    }

    public TicketTimelineEntry(Guid ticketId, string action, string actor, string note)
    {
        Id = Guid.NewGuid();
        TicketId = ticketId;
        Action = action;
        Actor = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim();
        Note = note.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid TicketId { get; private set; }
    public ServiceTicket? Ticket { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string Actor { get; private set; } = string.Empty;
    public string Note { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
}
