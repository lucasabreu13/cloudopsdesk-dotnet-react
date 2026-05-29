using CloudOpsDesk.Domain.Entities;

namespace CloudOpsDesk.Application.Abstractions;

public interface IOutboxRepository
{
    void Add(OutboxMessage message);
    Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, DateTimeOffset now, CancellationToken cancellationToken);
    Task<IReadOnlyList<OutboxMessage>> GetDeadLettersAsync(int take, CancellationToken cancellationToken);
}
