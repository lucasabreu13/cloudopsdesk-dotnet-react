namespace CloudOpsDesk.Domain.Entities;

public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public OutboxMessage(string type, string payload, string correlationId)
    {
        Id = Guid.NewGuid();
        Type = string.IsNullOrWhiteSpace(type) ? throw new ArgumentException("Message type is required.", nameof(type)) : type.Trim();
        Payload = string.IsNullOrWhiteSpace(payload) ? throw new ArgumentException("Payload is required.", nameof(payload)) : payload;
        CorrelationId = correlationId;
        OccurredAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string Type { get; private set; } = string.Empty;
    public string Payload { get; private set; } = string.Empty;
    public string CorrelationId { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset? ProcessedAt { get; private set; }
    public DateTimeOffset? NextAttemptAt { get; private set; }
    public DateTimeOffset? DeadLetteredAt { get; private set; }
    public int RetryCount { get; private set; }
    public string? LastError { get; private set; }

    public bool IsProcessed => ProcessedAt.HasValue;
    public bool IsDeadLettered => DeadLetteredAt.HasValue;

    public void MarkProcessed(DateTimeOffset now)
    {
        ProcessedAt = now;
        NextAttemptAt = null;
        LastError = null;
    }

    public void MarkFailed(Exception exception, DateTimeOffset now, int maxRetryCount = 5)
    {
        RetryCount++;
        LastError = exception.Message;

        if (RetryCount >= maxRetryCount)
        {
            DeadLetteredAt = now;
            NextAttemptAt = null;
            return;
        }

        var delaySeconds = Math.Min(Math.Pow(2, RetryCount) * 15, 300);
        NextAttemptAt = now.AddSeconds(delaySeconds);
    }
}
