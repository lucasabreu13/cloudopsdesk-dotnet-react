using CloudOpsDesk.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace CloudOpsDesk.Infrastructure.Messaging;

public sealed class OutboxProcessor(
    IOutboxRepository outbox,
    IIntegrationEventPublisher publisher,
    IUnitOfWork unitOfWork,
    ILogger<OutboxProcessor> logger) : IOutboxProcessor
{
    public async Task<int> DispatchPendingAsync(int batchSize, CancellationToken cancellationToken)
    {
        var messages = await outbox.GetPendingAsync(batchSize, cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                await publisher.PublishAsync(message.Type, message.Payload, message.CorrelationId, cancellationToken);
                message.MarkProcessed();
            }
            catch (Exception exception)
            {
                message.MarkFailed(exception);
                logger.LogWarning(exception, "Failed to publish outbox message {MessageId}.", message.Id);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return messages.Count;
    }
}
