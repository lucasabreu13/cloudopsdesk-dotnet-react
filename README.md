# CloudOpsDesk

CloudOpsDesk é um projeto full stack de portfólio criado para demonstrar habilidades de desenvolvimento .NET em um cenário realista de backend, cloud e suporte operacional.

O projeto simula uma plataforma multi-tenant de service desk, com APIs REST, persistência em SQL Server, fluxo de mensageria usando padrão Outbox, dashboard operacional em React, infraestrutura Dockerizada, pipelines CI/CD e observabilidade.

## Matriz de Competências

| Requisito da vaga | Onde aparece no projeto |
| --- | --- |
| C#/.NET + React | `src/CloudOpsDesk.Api`, `src/CloudOpsDesk.Worker`, `web` |
| .NET Core | API ASP.NET Core, Worker Service e EF Core em .NET 9 |
| Conhecimento de .NET Framework | `docs/net-framework-modernization.md` |
| SQL Server | Mapeamentos EF Core e `database/sql/001-operational-tuning.sql` |
| Triggers, stored procedures e tuning | Trigger SQL, procedure, indices filtrados e indices de cobertura |
| APIs REST | `TicketsController`, `TenantsController` |
| Idempotência em integrações | `IdempotencyKey` evita duplicidade em criação de tickets e no Outbox |
| Microsserviços e mensageria | API grava eventos no Outbox e Worker publica no RabbitMQ |
| Cloud/Azure | `azure-pipelines.yml`, serviços em containers e configuração por variáveis de ambiente |
| Docker | Dockerfiles da API, Worker e Web, além do `docker-compose.yml` |
| DevOps/pipelines | GitHub Actions e Azure DevOps YAML |
| Microsoft DevOps | `azure-pipelines.yml` |
| Testes | Testes xUnit de aplicação e API |
| Observabilidade | Health checks, tracing/metrics com OpenTelemetry e Jaeger no compose |
| Uso de IA/Copilot | `.github/copilot-instructions.md`, `docs/copilot-prompts.md` |

## Arquitetura

```mermaid
flowchart LR
    Web[Dashboard React] --> Api[API REST ASP.NET Core]
    Api --> Sql[(SQL Server)]
    Api --> Outbox[Tabela OutboxMessages]
    Worker[.NET Worker] --> Outbox
    Worker --> Rabbit[(RabbitMQ)]
    Api --> Otel[OpenTelemetry]
    Worker --> Otel
    Otel --> Jaeger[Jaeger UI]
```

## Como Rodar Localmente

```powershell
docker compose up --build
```

Abra:

- Web: `http://localhost:5173`
- Health check da API: `http://localhost:5080/health`
- OpenAPI JSON: `http://localhost:5080/openapi/v1.json`
- RabbitMQ: `http://localhost:15672` (`guest` / `guest`)
- Jaeger: `http://localhost:16686`

O app React também possui dados demo offline, então a interface pode ser avaliada mesmo antes de subir o backend.

## Comandos de Desenvolvimento

```powershell
dotnet restore CloudOpsDesk.sln
dotnet build CloudOpsDesk.sln
dotnet test CloudOpsDesk.sln

cd web
npm ci
npm run build
```

## Exemplos da API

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
  "dueAt": "2026-05-23T18:00:00Z",
  "idempotencyKey": "provider-event-789"
}
```

## Pontos Para Entrevista

- O isolamento multi-tenant é garantido por `TenantId` nas queries e nos índices.
- A criação de tickets aceita uma chave de idempotência para tratar retries de integrações sem duplicar ticket nem mensagem no Outbox.
- A API não publica diretamente no RabbitMQ dentro da transação HTTP; ela grava um registro no Outbox e o Worker faz o envio assíncrono.
- Os artefatos de SQL tuning mostram quando usar EF Core por produtividade e quando mover leituras críticas para stored procedures ou read models indexados.
- OpenTelemetry está configurado na API e no Worker para acompanhar traces entre requisições HTTP e processamento em background.
- As pipelines compilam backend, frontend, testes e containers, simulando um fluxo real de entrega.
