namespace CloudOpsDesk.Domain.Entities;

public sealed class AuditEvent
{
    private AuditEvent()
    {
    }

    public AuditEvent(string entityName, string entityId, string operation, string changedBy, string changeSet)
    {
        Id = Guid.NewGuid();
        EntityName = entityName;
        EntityId = entityId;
        Operation = operation;
        ChangedBy = changedBy;
        ChangeSet = changeSet;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid Id { get; private set; }
    public string EntityName { get; private set; } = string.Empty;
    public string EntityId { get; private set; } = string.Empty;
    public string Operation { get; private set; } = string.Empty;
    public string ChangedBy { get; private set; } = string.Empty;
    public string ChangeSet { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
}
