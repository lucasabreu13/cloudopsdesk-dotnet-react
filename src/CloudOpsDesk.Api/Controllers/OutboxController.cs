using CloudOpsDesk.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CloudOpsDesk.Api.Controllers;

[ApiController]
[Authorize(Policy = "CanAdminister")]
[Route("api/outbox")]
public sealed class OutboxController(IOutboxRepository outbox) : ControllerBase
{
    [HttpGet("dead-letters")]
    public async Task<ActionResult<IReadOnlyList<OutboxMessageResponse>>> DeadLetters(
        [FromQuery] int take = 25,
        CancellationToken cancellationToken = default)
    {
        var messages = await outbox.GetDeadLettersAsync(take, cancellationToken);

        return Ok(messages.Select(message => new OutboxMessageResponse(
            message.Id,
            message.Type,
            message.CorrelationId,
            message.OccurredAt,
            message.RetryCount,
            message.LastError,
            message.DeadLetteredAt)).ToList());
    }
}

public sealed record OutboxMessageResponse(
    Guid Id,
    string Type,
    string CorrelationId,
    DateTimeOffset OccurredAt,
    int RetryCount,
    string? LastError,
    DateTimeOffset? DeadLetteredAt);
