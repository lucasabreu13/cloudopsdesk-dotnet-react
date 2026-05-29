# CloudOpsDesk

CloudOpsDesk e um projeto full stack de portfolio criado para demonstrar habilidades de desenvolvimento .NET em um cenario realista de backend, cloud e suporte operacional.

O projeto simula uma plataforma multi-tenant de service desk, com APIs REST protegidas por JWT, persistencia em SQL Server, mensageria com padrao Outbox, cache Redis, dashboard operacional em React, infraestrutura Dockerizada, pipelines CI/CD e observabilidade.

## Matriz de Competencias

| Requisito da vaga | Onde aparece no projeto |
| --- | --- |
| C#/.NET + React | `src/CloudOpsDesk.Api`, `src/CloudOpsDesk.Worker`, `web` |
| .NET Core | API ASP.NET Core, Worker Service e EF Core em .NET 9 |
| Conhecimento de .NET Framework | `docs/net-framework-modernization.md` |
| SQL Server | Mapeamentos EF Core e `database/sql/001-operational-tuning.sql` |
| Triggers, stored procedures e tuning | Trigger SQL, procedure, indices filtrados e indices de cobertura |
| APIs REST | `TicketsController`, `TenantsController`, `AuthController` |
| Seguranca | JWT, policies por perfil e validacao de tenant por claim |
| Idempotencia em integracoes | `IdempotencyKey` evita duplicidade em criacao de tickets e no Outbox |
| Microsservicos e mensageria | API grava eventos no Outbox e Worker publica no RabbitMQ |
| Resiliencia | Outbox com retry, backoff, erro registrado e dead-letter logico |
| Performance | Paginacao/filtros no backend, indices SQL e cache Redis do dashboard |
| Cloud/Azure | `azure-pipelines.yml`, containers e `docs/azure-deployment.md` |
| Docker | Dockerfiles da API, Worker e Web, alem do `docker-compose.yml` |
| DevOps/pipelines | GitHub Actions e Azure DevOps YAML |
| Microsoft DevOps | `azure-pipelines.yml` |
| Testes | Testes xUnit de aplicacao e API, incluindo auth, paginacao e idempotencia |
| Observabilidade | Health checks, correlation ID, logs estruturados, OpenTelemetry e Jaeger |
| Uso de IA/Copilot | `.github/copilot-instructions.md`, `docs/copilot-prompts.md` |

## Arquitetura

```mermaid
flowchart LR
    Web[Dashboard React] --> Auth[JWT Token]
    Auth --> Api[API REST ASP.NET Core]
    Api --> Sql[(SQL Server)]
    Api --> Redis[(Redis Cache)]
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
- Redis: `localhost:6379`

O app React tambem possui dados demo offline, entao a interface pode ser avaliada mesmo antes de subir o backend.

## Comandos de Desenvolvimento

```powershell
dotnet restore CloudOpsDesk.sln
dotnet build CloudOpsDesk.sln
dotnet test CloudOpsDesk.sln

cd web
npm ci
npm run build
```

## Autenticacao Demo

```http
POST http://localhost:5080/api/auth/token
Content-Type: application/json

{
  "username": "lucas.demo",
  "password": "CloudOpsDesk!2026",
  "role": "Admin",
  "tenantSlug": "retail-cloud"
}
```

Use o token retornado nas chamadas protegidas:

```http
Authorization: Bearer {accessToken}
X-Correlation-ID: demo-entrevista-001
```

## Exemplos da API

```http
GET http://localhost:5080/api/tenants
GET http://localhost:5080/api/tenants/retail-cloud/tickets/dashboard
GET http://localhost:5080/api/tenants/retail-cloud/tickets?status=Open&priority=High&page=1&pageSize=25&sortBy=updatedAt&sortDirection=desc
GET http://localhost:5080/api/outbox/dead-letters
```

```http
POST http://localhost:5080/api/tenants/retail-cloud/tickets
Content-Type: application/json
Authorization: Bearer {accessToken}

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

- O isolamento multi-tenant e garantido por `TenantId` nas queries e reforcado por claim `tenant_slug` no JWT.
- A API usa policies (`Admin`, `Agent`, `Viewer`) para separar leitura, operacao e administracao.
- A criacao de tickets aceita uma chave de idempotencia para tratar retries de integracoes sem duplicar ticket nem mensagem no Outbox.
- A API nao publica diretamente no RabbitMQ dentro da transacao HTTP; ela grava um registro no Outbox e o Worker faz o envio assincrono.
- O Outbox tem retry com backoff, registro de erro e dead-letter logico para falhas recorrentes.
- A busca de tickets usa filtros, paginacao e ordenacao no backend, evitando carregar a tabela inteira no React.
- O dashboard usa cache distribuido com Redis quando configurado e cache em memoria no modo local/teste.
- O middleware de correlation ID ajuda a rastrear uma requisicao entre logs, traces e chamadas HTTP.
- OpenTelemetry esta configurado na API e no Worker para acompanhar traces entre requisicoes HTTP e processamento em background.
- As pipelines compilam backend, frontend, testes e containers, simulando um fluxo real de entrega.
