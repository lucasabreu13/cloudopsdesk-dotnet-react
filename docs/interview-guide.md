# Interview Guide

Use this project as a proof artifact, not as a perfect production product.

## 60-second pitch

CloudOpsDesk is a multi-tenant service desk built with ASP.NET Core, React, SQL Server and RabbitMQ. It shows REST APIs, EF Core, SQL tuning, an outbox-based messaging flow, Docker, CI/CD, tests and OpenTelemetry. I built it to demonstrate how I structure backend systems that need reliability, observability and clean delivery practices.

## What to show first

1. `README.md` skill matrix.
2. `src/CloudOpsDesk.Api/Controllers/TicketsController.cs` for REST API.
3. `src/CloudOpsDesk.Application/Tickets/TicketService.cs` for use cases and outbox creation.
4. `src/CloudOpsDesk.Infrastructure/Persistence/CloudOpsDeskDbContext.cs` for EF mappings, indexes and audit.
5. `database/sql/001-operational-tuning.sql` for SQL Server trigger/procedure/tuning.
6. `src/CloudOpsDesk.Worker/Worker.cs` for background dispatch.
7. `web/src/App.tsx` for React/TypeScript UI.
8. `.github/workflows/ci.yml` and `azure-pipelines.yml` for DevOps.

## Questions you can answer

**Why outbox instead of publishing directly?**  
Because event dispatch should not make the HTTP transaction dependent on broker availability. SQL receives the state change and event atomically, then the Worker retries.

**Where is tenant isolation?**  
Every ticket query receives a tenant resolved from slug and filters by `TenantId`. SQL indexes are also tenant-first.

**How would you improve for production?**  
Add authentication/authorization, migrations per release, a dead-letter queue, dashboards in Grafana, secrets in Azure Key Vault and load tests on the hot API paths.

**Where does .NET Framework fit?**  
The project is modern .NET, but `docs/net-framework-modernization.md` explains how I would wrap or migrate legacy .NET Framework integrations without blocking new .NET Core services.
