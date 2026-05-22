namespace CloudOpsDesk.Application.Tickets;

public sealed record DashboardResponse(
    string Tenant,
    int TotalTickets,
    int OpenTickets,
    int CriticalTickets,
    int OverdueTickets,
    double AverageResolutionHours,
    IReadOnlyList<TicketResponse> LatestTickets);
