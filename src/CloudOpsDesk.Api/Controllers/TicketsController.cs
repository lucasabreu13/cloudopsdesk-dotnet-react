using CloudOpsDesk.Application.Tickets;
using CloudOpsDesk.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloudOpsDesk.Api.Controllers;

[ApiController]
[Authorize(Policy = "CanViewTickets")]
[Route("api/tenants/{tenantSlug}/tickets")]
public sealed class TicketsController(TicketService tickets) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<ActionResult<DashboardResponse>> Dashboard(string tenantSlug, CancellationToken cancellationToken)
    {
        return Ok(await tickets.GetDashboardAsync(tenantSlug, cancellationToken));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TicketResponse>>> Search(
        string tenantSlug,
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        [FromQuery] string sortBy = "updatedAt",
        [FromQuery] string sortDirection = "desc",
        CancellationToken cancellationToken = default)
    {
        return Ok(await tickets.SearchAsync(tenantSlug, status, priority, query, page, pageSize, sortBy, sortDirection, cancellationToken));
    }

    [HttpPost]
    [Authorize(Policy = "CanManageTickets")]
    public async Task<ActionResult<TicketResponse>> Create(
        string tenantSlug,
        CreateTicketRequest request,
        CancellationToken cancellationToken)
    {
        var result = await tickets.CreateAsync(tenantSlug, request, cancellationToken);

        if (!result.Created)
        {
            return Ok(result.Ticket);
        }

        return CreatedAtAction(nameof(Search), new { tenantSlug }, result.Ticket);
    }

    [HttpPut("{ticketId:guid}/assignment")]
    [Authorize(Policy = "CanManageTickets")]
    public async Task<ActionResult<TicketResponse>> Assign(
        string tenantSlug,
        Guid ticketId,
        AssignTicketRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await tickets.AssignAsync(tenantSlug, ticketId, request, cancellationToken));
    }

    [HttpPut("{ticketId:guid}/start")]
    [Authorize(Policy = "CanManageTickets")]
    public async Task<ActionResult<TicketResponse>> StartWork(
        string tenantSlug,
        Guid ticketId,
        [FromBody] AssignTicketRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await tickets.StartWorkAsync(tenantSlug, ticketId, request.Agent, cancellationToken));
    }

    [HttpPut("{ticketId:guid}/priority")]
    [Authorize(Policy = "CanManageTickets")]
    public async Task<ActionResult<TicketResponse>> ChangePriority(
        string tenantSlug,
        Guid ticketId,
        ChangePriorityRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await tickets.ChangePriorityAsync(tenantSlug, ticketId, request, cancellationToken));
    }

    [HttpPut("{ticketId:guid}/waiting")]
    [Authorize(Policy = "CanManageTickets")]
    public async Task<ActionResult<TicketResponse>> WaitForCustomer(
        string tenantSlug,
        Guid ticketId,
        WaitForCustomerRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await tickets.WaitForCustomerAsync(tenantSlug, ticketId, request, cancellationToken));
    }

    [HttpPut("{ticketId:guid}/resolve")]
    [Authorize(Policy = "CanManageTickets")]
    public async Task<ActionResult<TicketResponse>> Resolve(
        string tenantSlug,
        Guid ticketId,
        ResolveTicketRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await tickets.ResolveAsync(tenantSlug, ticketId, request, cancellationToken));
    }
}
