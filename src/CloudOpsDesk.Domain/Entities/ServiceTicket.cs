using CloudOpsDesk.Domain.Enums;

namespace CloudOpsDesk.Domain.Entities;

public sealed class ServiceTicket
{
    private readonly List<TicketTimelineEntry> _timeline = [];

    private ServiceTicket()
    {
    }

    public ServiceTicket(
        Guid tenantId,
        string title,
        string description,
        TicketPriority priority,
        TicketSource source,
        string requesterEmail,
        DateTimeOffset? dueAt = null,
        string? idempotencyKey = null)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("Tenant id is required.", nameof(tenantId));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Ticket title is required.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(requesterEmail))
        {
            throw new ArgumentException("Requester e-mail is required.", nameof(requesterEmail));
        }

        var normalizedIdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey)
            ? null
            : idempotencyKey.Trim();

        if (normalizedIdempotencyKey?.Length > 120)
        {
            throw new ArgumentException("Idempotency key must be at most 120 characters.", nameof(idempotencyKey));
        }

        Id = Guid.NewGuid();
        TenantId = tenantId;
        Title = title.Trim();
        Description = description.Trim();
        Priority = priority;
        Source = source;
        RequesterEmail = requesterEmail.Trim().ToLowerInvariant();
        IdempotencyKey = normalizedIdempotencyKey;
        Status = TicketStatus.Open;
        DueAt = dueAt;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;

        AddTimeline("Ticket aberto", "system", $"Prioridade {Priority} via {Source}.");
    }

    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public Tenant? Tenant { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public TicketPriority Priority { get; private set; }
    public TicketStatus Status { get; private set; }
    public TicketSource Source { get; private set; }
    public string RequesterEmail { get; private set; } = string.Empty;
    public string? IdempotencyKey { get; private set; }
    public string? AssignedTo { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? DueAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public IReadOnlyCollection<TicketTimelineEntry> Timeline => _timeline.AsReadOnly();

    public bool IsOverdue(DateTimeOffset now) => Status is not TicketStatus.Resolved and not TicketStatus.Closed
        && DueAt.HasValue
        && DueAt.Value < now;

    public void Assign(string agent)
    {
        if (string.IsNullOrWhiteSpace(agent))
        {
            throw new ArgumentException("Agent is required.", nameof(agent));
        }

        AssignedTo = agent.Trim();
        Touch();
        AddTimeline("Ticket atribuido", agent, $"Responsavel: {AssignedTo}.");
    }

    public void StartWork(string agent)
    {
        EnsureNotClosed();
        Status = TicketStatus.InProgress;
        AssignedTo ??= agent.Trim();
        Touch();
        AddTimeline("Atendimento iniciado", agent, "Ticket movido para InProgress.");
    }

    public void WaitForCustomer(string agent, string note)
    {
        EnsureNotClosed();
        Status = TicketStatus.WaitingForCustomer;
        Touch();
        AddTimeline("Aguardando cliente", agent, note);
    }

    public void Resolve(string agent, string resolution)
    {
        EnsureNotClosed();
        Status = TicketStatus.Resolved;
        ResolvedAt = DateTimeOffset.UtcNow;
        Touch();
        AddTimeline("Ticket resolvido", agent, resolution);
    }

    public void Reopen(string agent, string reason)
    {
        if (Status is not TicketStatus.Resolved and not TicketStatus.Closed)
        {
            throw new InvalidOperationException("Only resolved or closed tickets can be reopened.");
        }

        Status = TicketStatus.Open;
        ResolvedAt = null;
        Touch();
        AddTimeline("Ticket reaberto", agent, reason);
    }

    public void ChangePriority(TicketPriority priority, string agent, string reason)
    {
        EnsureNotClosed();
        Priority = priority;
        Touch();
        AddTimeline("Prioridade alterada", agent, reason);
    }

    private void EnsureNotClosed()
    {
        if (Status is TicketStatus.Closed)
        {
            throw new InvalidOperationException("Closed tickets cannot be changed.");
        }
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;

    private void AddTimeline(string action, string actor, string note)
    {
        _timeline.Add(new TicketTimelineEntry(Id, action, actor, note));
    }
}
