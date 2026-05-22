# Architecture Notes

CloudOpsDesk uses a pragmatic clean architecture:

- `Domain`: business entities and invariants.
- `Application`: use cases, DTOs and repository contracts.
- `Infrastructure`: EF Core, SQL Server mappings, RabbitMQ publishing and dependency injection.
- `Api`: REST controllers, health checks, OpenTelemetry and JSON contracts.
- `Worker`: background outbox dispatcher.
- `web`: React + TypeScript operations dashboard.

## Flow

1. React calls the REST API.
2. API resolves tenant by slug and executes the use case.
3. EF Core persists the ticket and an outbox message in the same SQL Server transaction.
4. Worker polls pending outbox messages.
5. Worker publishes integration events to RabbitMQ and marks messages as processed.
6. OpenTelemetry exports API and Worker telemetry to Jaeger.

## Why Outbox

Publishing directly to RabbitMQ inside an HTTP request can lose events if SQL commits and the broker publish fails, or duplicate events if the broker succeeds and SQL rolls back. The outbox pattern keeps the state change and event record in the same database transaction, then retries dispatch separately.

## Scale Path

- Start with EF Core queries and indexes.
- Move high-volume dashboard reads to `dbo.usp_GetTenantTicketMetrics`.
- Split Worker into a separate deployment and scale replicas by pending outbox depth.
- Add tenant-level partitioning if table volume grows beyond index selectivity.
