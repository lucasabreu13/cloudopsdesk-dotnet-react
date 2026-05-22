# CloudOpsDesk

CloudOpsDesk is a portfolio full-stack project built to demonstrate senior .NET delivery skills in a realistic backend/cloud support domain.

It models a multi-tenant service desk with REST APIs, SQL Server persistence, an outbox-based messaging flow, a React operations dashboard, Dockerized infrastructure, CI/CD pipelines and observability hooks.

## Skill Matrix

| Job requirement | Where it appears |
| --- | --- |
| C#/.NET + React | `src/CloudOpsDesk.Api`, `src/CloudOpsDesk.Worker`, `web` |
| .NET Core | ASP.NET Core API, Worker Service, EF Core on .NET 9 |
| .NET Framework awareness | `docs/net-framework-modernization.md` |
| SQL Server | EF Core mappings, `database/sql/001-operational-tuning.sql` |
| triggers, stored procedures, tuning | SQL trigger, procedure, filtered/covering indexes |
| APIs REST | `TicketsController`, `TenantsController` |
| microsservices and messaging | API writes outbox, Worker dispatches events to RabbitMQ |
| Cloud/Azure | `azure-pipelines.yml`, containerized services, config by environment variables |
| Docker | API, Worker and Web Dockerfiles plus `docker-compose.yml` |
| DevOps/pipelines | GitHub Actions and Azure DevOps YAML |
| Microsoft DevOps | `azure-pipelines.yml` |
| tests | xUnit application and API tests |
| observability | health checks, OpenTelemetry tracing/metrics, Jaeger in compose |
| AI/Copilot usage | `.github/copilot-instructions.md`, `docs/copilot-prompts.md` |

## Architecture

```mermaid
flowchart LR
    Web[React dashboard] --> Api[ASP.NET Core REST API]
    Api --> Sql[(SQL Server)]
    Api --> Outbox[OutboxMessages table]
    Worker[.NET Worker] --> Outbox
    Worker --> Rabbit[(RabbitMQ)]
    Api --> Otel[OpenTelemetry]
    Worker --> Otel
    Otel --> Jaeger[Jaeger UI]
```

## Run Locally

```powershell
docker compose up --build
```

Open:

- Web: `http://localhost:5173`
- API health: `http://localhost:5080/health`
- OpenAPI JSON: `http://localhost:5080/openapi/v1.json`
- RabbitMQ: `http://localhost:15672` (`guest` / `guest`)
- Jaeger: `http://localhost:16686`

The React app also has offline demo data, so it can be reviewed even before the backend is up.

## Developer Commands

```powershell
dotnet restore CloudOpsDesk.sln
dotnet build CloudOpsDesk.sln
dotnet test CloudOpsDesk.sln

cd web
npm ci
npm run build
```

## API Examples

```http
GET http://localhost:5080/api/tenants
GET http://localhost:5080/api/tenants/retail-cloud/tickets/dashboard
GET http://localhost:5080/api/tenants/retail-cloud/tickets?status=Open&priority=High
```

```http
POST http://localhost:5080/api/tenants/retail-cloud/tickets
Content-Type: application/json

{
  "title": "Webhook duplicando pedidos",
  "description": "Retry do provedor deve ser tratado com idempotencia.",
  "priority": "High",
  "source": "Api",
  "requesterEmail": "cliente@example.com",
  "dueAt": "2026-05-23T18:00:00Z"
}
```

## Interview Talking Points

- Multi-tenant isolation is enforced by `TenantId` in queries and indexes.
- The API never publishes directly to RabbitMQ inside the HTTP transaction; it writes an outbox record and the Worker dispatches asynchronously.
- SQL tuning assets show when to use EF Core for productivity and when to move hot dashboard reads to stored procedures/indexed read models.
- OpenTelemetry is wired into API/Worker so traces can be followed through HTTP and background processing.
- Pipelines build backend, frontend, tests and containers, mirroring a real delivery flow.
