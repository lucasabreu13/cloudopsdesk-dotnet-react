namespace CloudOpsDesk.Application.Tickets;

public sealed record CreateTicketResult(TicketResponse Ticket, bool Created);
