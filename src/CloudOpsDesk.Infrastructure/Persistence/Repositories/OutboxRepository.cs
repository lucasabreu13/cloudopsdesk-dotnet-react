using CloudOpsDesk.Application.Abstractions;
using CloudOpsDesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CloudOpsDesk.Infrastructure.Persistence.Repositories;

public sealed class OutboxRepository(CloudOpsDeskDbContext dbContext) : IOutboxRepository
{
    public void Add(OutboxMessage message) => dbContext.OutboxMessages.Add(message);

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingAsync(int batchSize, CancellationToken cancellationToken)
    {
        return await dbContext.OutboxMessages
            .Where(message => message.ProcessedAt == null && message.RetryCount < 5)
            .OrderBy(message => message.OccurredAt)
            .Take(Math.Clamp(batchSize, 1, 100))
            .ToListAsync(cancellationToken);
    }
}
