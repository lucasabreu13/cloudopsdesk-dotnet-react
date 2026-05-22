using CloudOpsDesk.Domain.Enums;

namespace CloudOpsDesk.Application.Tickets;

public sealed record AssignTicketRequest(string Agent);

public sealed record ChangePriorityRequest(TicketPriority Priority, string Agent, string Reason);

public sealed record ResolveTicketRequest(string Agent, string Resolution);

public sealed record WaitForCustomerRequest(string Agent, string Note);
