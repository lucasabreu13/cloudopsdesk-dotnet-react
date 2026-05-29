/*
    CloudOpsDesk SQL Server script
    Shows stored procedure, trigger and performance indexes for the interview scope.
    Run after the API creates the schema with EF Core.
*/

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ServiceTickets_Tenant_Status_Priority_Covering')
BEGIN
    CREATE INDEX IX_ServiceTickets_Tenant_Status_Priority_Covering
        ON dbo.ServiceTickets (TenantId, Status, Priority, UpdatedAt DESC)
        INCLUDE (Title, RequesterEmail, AssignedTo, DueAt, Source);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_ServiceTickets_Tenant_IdempotencyKey')
BEGIN
    CREATE UNIQUE INDEX UX_ServiceTickets_Tenant_IdempotencyKey
        ON dbo.ServiceTickets (TenantId, IdempotencyKey)
        WHERE IdempotencyKey IS NOT NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OutboxMessages_Dispatch_Pending')
BEGIN
    CREATE INDEX IX_OutboxMessages_Dispatch_Pending
        ON dbo.OutboxMessages (NextAttemptAt, OccurredAt)
        INCLUDE (Type, CorrelationId, RetryCount, LastError)
        WHERE ProcessedAt IS NULL AND DeadLetteredAt IS NULL;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_OutboxMessages_DeadLetters')
BEGIN
    CREATE INDEX IX_OutboxMessages_DeadLetters
        ON dbo.OutboxMessages (DeadLetteredAt DESC)
        INCLUDE (Type, CorrelationId, RetryCount, LastError)
        WHERE DeadLetteredAt IS NOT NULL;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetTenantTicketMetrics
    @TenantId uniqueidentifier
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        COUNT_BIG(1) AS TotalTickets,
        SUM(CASE WHEN Status IN ('Open', 'InProgress', 'WaitingForCustomer') THEN 1 ELSE 0 END) AS OpenTickets,
        SUM(CASE WHEN Priority = 'Critical' THEN 1 ELSE 0 END) AS CriticalTickets,
        SUM(CASE WHEN DueAt IS NOT NULL AND DueAt < SYSUTCDATETIME() AND Status NOT IN ('Resolved', 'Closed') THEN 1 ELSE 0 END) AS OverdueTickets,
        AVG(CASE WHEN ResolvedAt IS NOT NULL THEN DATEDIFF(MINUTE, CreatedAt, ResolvedAt) / 60.0 END) AS AverageResolutionHours
    FROM dbo.ServiceTickets WITH (INDEX(IX_ServiceTickets_Tenant_Status_Priority_Covering))
    WHERE TenantId = @TenantId;
END;
GO

CREATE OR ALTER TRIGGER dbo.trg_ServiceTickets_AuditStatusChange
ON dbo.ServiceTickets
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.AuditEvents
    (
        Id,
        EntityName,
        EntityId,
        Operation,
        ChangedBy,
        ChangeSet,
        CreatedAt
    )
    SELECT
        NEWID(),
        'ServiceTicket',
        CONVERT(nvarchar(80), inserted.Id),
        'StatusChanged',
        COALESCE(inserted.AssignedTo, 'system'),
        CONCAT(
            '{"from":"', deleted.Status,
            '","to":"', inserted.Status,
            '","priority":"', inserted.Priority,
            '"}'
        ),
        SYSUTCDATETIME()
    FROM inserted
    INNER JOIN deleted ON deleted.Id = inserted.Id
    WHERE ISNULL(inserted.Status, '') <> ISNULL(deleted.Status, '');
END;
GO
