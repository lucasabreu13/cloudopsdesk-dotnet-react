using System.Text.Json;
using CloudOpsDesk.Application.Abstractions;
using CloudOpsDesk.Application.Common;
using CloudOpsDesk.Application.IntegrationEvents;
using CloudOpsDesk.Domain.Entities;
using CloudOpsDesk.Domain.Enums;

namespace CloudOpsDesk.Application.Tickets;

public sealed class TicketService(
    ITenantRepository tenants,
    ITicketRepository tickets,
    IOutboxRepository outbox,
    IDashboardCache dashboardCache,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public async Task<DashboardResponse> GetDashboardAsync(string tenantSlug, CancellationToken cancellationToken)
    {
        var tenant = await GetTenantAsync(tenantSlug, cancellationToken);
        var cachedDashboard = await dashboardCache.GetAsync(tenant.Slug, cancellationToken);

        if (cachedDashboard is not null)
        {
            return cachedDashboard;
        }

        var searchResult = await tickets.SearchAsync(new TicketSearchFilter(tenant.Id, PageSize: 200), cancellationToken);
        var allTickets = searchResult.Items;
        var resolvedTickets = allTickets.Where(ticket => ticket.ResolvedAt.HasValue).ToList();

        var dashboard = new DashboardResponse(
            tenant.Name,
            allTickets.Count,
            allTickets.Count(ticket => ticket.Status is TicketStatus.Open or TicketStatus.InProgress or TicketStatus.WaitingForCustomer),
            allTickets.Count(ticket => ticket.Priority is TicketPriority.Critical),
            allTickets.Count(ticket => ticket.IsOverdue(clock.UtcNow)),
            resolvedTickets.Count == 0
            ? 0
            : Math.Round(resolvedTickets.Average(ticket => (ticket.ResolvedAt!.Value - ticket.CreatedAt).TotalHours), 1),
            allTickets
                .OrderByDescending(ticket => ticket.UpdatedAt)
                .Take(8)
                .Select(ToResponse)
                .ToList());

        await dashboardCache.SetAsync(tenant.Slug, dashboard, cancellationToken);

        return dashboard;
    }

    public async Task<PagedResponse<TicketResponse>> SearchAsync(
        string tenantSlug,
        TicketStatus? status,
        TicketPriority? priority,
        string? query,
        int page,
        int pageSize,
        string sortBy,
        string sortDirection,
        CancellationToken cancellationToken)
    {
        var tenant = await GetTenantAsync(tenantSlug, cancellationToken);
        var result = await tickets.SearchAsync(
            new TicketSearchFilter(tenant.Id, query, status, priority, Page: page, PageSize: pageSize, SortBy: sortBy, SortDirection: sortDirection),
            cancellationToken);

        return new PagedResponse<TicketResponse>(
            result.Items.Select(ToResponse).ToList(),
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages);
    }

    public async Task<CreateTicketResult> CreateAsync(string tenantSlug, CreateTicketRequest request, CancellationToken cancellationToken)
    {
        var tenant = await GetTenantAsync(tenantSlug, cancellationToken);
        var idempotencyKey = NormalizeIdempotencyKey(request.IdempotencyKey);

        if (idempotencyKey is not null)
        {
            var existingTicket = await tickets.GetByIdempotencyKeyAsync(tenant.Id, idempotencyKey, cancellationToken);

            if (existingTicket is not null)
            {
                return new CreateTicketResult(ToResponse(existingTicket), false);
            }
        }

        var ticket = new ServiceTicket(
            tenant.Id,
            request.Title,
            request.Description,
            request.Priority,
            request.Source,
            request.RequesterEmail,
            request.DueAt,
            idempotencyKey);

        tickets.Add(ticket);
        AddOutboxMessage(new TicketOpenedIntegrationEvent(
            ticket.Id,
            ticket.TenantId,
            ticket.Title,
            ticket.Priority,
            ticket.RequesterEmail,
            ticket.CreatedAt));

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await dashboardCache.RemoveAsync(tenant.Slug, cancellationToken);

        return new CreateTicketResult(ToResponse(ticket), true);
    }

    public async Task<TicketResponse> AssignAsync(string tenantSlug, Guid ticketId, AssignTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = await GetTicketAsync(tenantSlug, ticketId, cancellationToken);
        ticket.Assign(request.Agent);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await dashboardCache.RemoveAsync(tenantSlug, cancellationToken);

        return ToResponse(ticket);
    }

    public async Task<TicketResponse> StartWorkAsync(string tenantSlug, Guid ticketId, string agent, CancellationToken cancellationToken)
    {
        var ticket = await GetTicketAsync(tenantSlug, ticketId, cancellationToken);
        ticket.StartWork(agent);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await dashboardCache.RemoveAsync(tenantSlug, cancellationToken);

        return ToResponse(ticket);
    }

    public async Task<TicketResponse> WaitForCustomerAsync(string tenantSlug, Guid ticketId, WaitForCustomerRequest request, CancellationToken cancellationToken)
    {
        var ticket = await GetTicketAsync(tenantSlug, ticketId, cancellationToken);
        ticket.WaitForCustomer(request.Agent, request.Note);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await dashboardCache.RemoveAsync(tenantSlug, cancellationToken);

        return ToResponse(ticket);
    }

    public async Task<TicketResponse> ChangePriorityAsync(string tenantSlug, Guid ticketId, ChangePriorityRequest request, CancellationToken cancellationToken)
    {
        var ticket = await GetTicketAsync(tenantSlug, ticketId, cancellationToken);
        ticket.ChangePriority(request.Priority, request.Agent, request.Reason);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await dashboardCache.RemoveAsync(tenantSlug, cancellationToken);

        return ToResponse(ticket);
    }

    public async Task<TicketResponse> ResolveAsync(string tenantSlug, Guid ticketId, ResolveTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = await GetTicketAsync(tenantSlug, ticketId, cancellationToken);
        ticket.Resolve(request.Agent, request.Resolution);

        AddOutboxMessage(new TicketResolvedIntegrationEvent(
            ticket.Id,
            ticket.TenantId,
            request.Agent,
            ticket.ResolvedAt!.Value - ticket.CreatedAt,
            ticket.ResolvedAt.Value));

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await dashboardCache.RemoveAsync(tenantSlug, cancellationToken);

        return ToResponse(ticket);
    }

    private async Task<ServiceTicket> GetTicketAsync(string tenantSlug, Guid ticketId, CancellationToken cancellationToken)
    {
        var tenant = await GetTenantAsync(tenantSlug, cancellationToken);
        var ticket = await tickets.GetAsync(tenant.Id, ticketId, cancellationToken);

        return ticket ?? throw new ResourceNotFoundException($"Ticket '{ticketId}' was not found.");
    }

    private async Task<CloudOpsDesk.Domain.Entities.Tenant> GetTenantAsync(string tenantSlug, CancellationToken cancellationToken)
    {
        var tenant = await tenants.GetBySlugAsync(tenantSlug, cancellationToken);

        if (tenant is null || !tenant.IsActive)
        {
            throw new ResourceNotFoundException($"Tenant '{tenantSlug}' was not found.");
        }

        return tenant;
    }

    private void AddOutboxMessage<TEvent>(TEvent integrationEvent)
        where TEvent : notnull
    {
        var payload = JsonSerializer.Serialize(integrationEvent, SerializerOptions);
        var message = new OutboxMessage(typeof(TEvent).Name, payload, Guid.NewGuid().ToString("N"));
        outbox.Add(message);
    }

    private static string? NormalizeIdempotencyKey(string? idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return null;
        }

        var normalized = idempotencyKey.Trim();

        if (normalized.Length > 120)
        {
            throw new ArgumentException("Idempotency key must be at most 120 characters.", nameof(idempotencyKey));
        }

        return normalized;
    }

    private static TicketResponse ToResponse(ServiceTicket ticket)
    {
        return new TicketResponse(
            ticket.Id,
            ticket.TenantId,
            ticket.Title,
            ticket.Description,
            ticket.Priority,
            ticket.Status,
            ticket.Source,
            ticket.RequesterEmail,
            ticket.AssignedTo,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            ticket.DueAt,
            ticket.ResolvedAt,
            ticket.Timeline
                .OrderBy(entry => entry.CreatedAt)
                .Select(entry => new TicketTimelineResponse(entry.Action, entry.Actor, entry.Note, entry.CreatedAt))
                .ToList());
    }
}
