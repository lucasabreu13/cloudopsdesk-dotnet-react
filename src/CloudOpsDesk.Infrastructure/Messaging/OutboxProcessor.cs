using CloudOpsDesk.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace CloudOpsDesk.Infrastructure.Messaging;

public sealed class OutboxProcessor(
    IOutboxRepository outbox,
    IIntegrationEventPublisher publisher,
    IUnitOfWork unitOfWork,
    IClock clock,
    ILogger<OutboxProcessor> logger) : IOutboxProcessor
{
    public async Task<int> DispatchPendingAsync(int batchSize, CancellationToken cancellationToken)
    {
        var messages = await outbox.GetPendingAsync(batchSize, clock.UtcNow, cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                await publisher.PublishAsync(message.Type, message.Payload, message.CorrelationId, cancellationToken);
                message.MarkProcessed(clock.UtcNow);
            }
            catch (Exception exception)
            {
                message.MarkFailed(exception, clock.UtcNow);
                logger.LogWarning(
                    exception,
                    "Failed to publish outbox message {MessageId}. RetryCount={RetryCount} DeadLettered={DeadLettered}.",
                    message.Id,
                    message.RetryCount,
                    message.IsDeadLettered);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return messages.Count;
    }
}
