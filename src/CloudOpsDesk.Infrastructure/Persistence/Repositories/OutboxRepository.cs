using CloudOpsDesk.Application.Abstractions;
using CloudOpsDesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CloudOpsDesk.Infrastructure.Persistence.Repositories;

public sealed class OutboxRepository(CloudOpsDeskDbContext dbContext) : IOutboxRepository
{
    public void Add(OutboxMessage message) => dbContext.OutboxMessages.Add(message);

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, DateTimeOffset now, CancellationToken cancellationToken)
    {
        return await dbContext.OutboxMessages
            .Where(message =>
                message.ProcessedAt == null
                && message.DeadLetteredAt == null
                && (message.NextAttemptAt == null || message.NextAttemptAt <= now))
            .OrderBy(message => message.OccurredAt)
            .Take(Math.Clamp(batchSize, 1, 100))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetDeadLettersAsync(int take, CancellationToken cancellationToken)
    {
        return await dbContext.OutboxMessages
            .Where(message => message.DeadLetteredAt != null)
            .OrderByDescending(message => message.DeadLetteredAt)
            .Take(Math.Clamp(take, 1, 100))
            .ToListAsync(cancellationToken);
    }
}
