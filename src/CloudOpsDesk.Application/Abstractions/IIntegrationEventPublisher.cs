namespace CloudOpsDesk.Application.Abstractions;

public interface IIntegrationEventPublisher
{
    Task PublishAsync(string type, string payload, string correlationId, CancellationToken cancellationToken);
}
