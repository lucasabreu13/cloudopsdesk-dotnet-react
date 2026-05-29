# Notas de Arquitetura

CloudOpsDesk usa uma arquitetura limpa pragmatica:

- `Domain`: entidades de negocio e invariantes.
- `Application`: casos de uso, DTOs e contratos de repositorio.
- `Infrastructure`: EF Core, SQL Server, Redis, RabbitMQ e injecao de dependencia.
- `Api`: controllers REST, JWT, policies, health checks, correlation ID e OpenTelemetry.
- `Worker`: dispatcher do Outbox em background.
- `web`: dashboard React + TypeScript.

## Fluxo Principal

1. O React autentica em `POST /api/auth/token` e recebe um JWT.
2. O React chama a API enviando `Authorization: Bearer` e, opcionalmente, `X-Correlation-ID`.
3. A API valida role, tenant claim e parametros da rota.
4. O caso de uso consulta ou altera tickets sempre filtrando por `TenantId`.
5. Alteracoes de ticket gravam o estado e a mensagem de Outbox na mesma transacao SQL.
6. O Worker busca mensagens pendentes, publica no RabbitMQ e marca como processadas.
7. Falhas no publish entram em retry com backoff; depois do limite, viram dead-letter logico.
8. OpenTelemetry exporta traces e metricas para o Jaeger.

## Por Que Outbox

Publicar diretamente no RabbitMQ dentro da requisicao HTTP cria risco de inconsistencias: o SQL pode commitar e o broker falhar, ou o broker publicar e o SQL dar rollback. O Outbox guarda a mudanca de estado e o evento na mesma transacao, deixando o envio assincrono para o Worker.

## Cache

O dashboard usa `IDashboardCache`. Em Docker, a implementacao usa Redis. Em teste ou execucao local sem Redis, cai para cache em memoria. Mutacoes de ticket invalidam o cache do tenant.

## Caminho de Escala

- Comecar com EF Core, filtros no backend e indices tenant-first.
- Usar Redis para reduzir leituras repetidas do dashboard.
- Mover leituras de alto volume para `dbo.usp_GetTenantTicketMetrics`.
- Escalar o Worker por profundidade do Outbox.
- Separar API, Worker, Redis, SQL Server e RabbitMQ em recursos independentes no Azure.
- Adicionar particionamento por tenant caso o volume deixe os indices pouco seletivos.
