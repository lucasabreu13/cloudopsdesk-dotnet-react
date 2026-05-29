# Guia Para Entrevista

Use este projeto como um artefato de prova, nao como um produto perfeito de producao.

## Pitch de 60 segundos

CloudOpsDesk e um service desk multi-tenant feito com ASP.NET Core, React, SQL Server, Redis e RabbitMQ. Ele mostra APIs REST com JWT, policies por perfil, EF Core, SQL tuning, idempotencia, Outbox com retry/dead-letter, Docker, CI/CD, testes e OpenTelemetry. Eu montei o projeto para demonstrar como estruturo sistemas backend que precisam de confiabilidade, seguranca, observabilidade e entrega continua.

## O Que Mostrar Primeiro

1. `README.md` pela matriz de competencias.
2. `src/CloudOpsDesk.Api/Controllers/AuthController.cs` para JWT demo.
3. `src/CloudOpsDesk.Api/Controllers/TicketsController.cs` para API REST, policies e paginacao.
4. `src/CloudOpsDesk.Application/Tickets/TicketService.cs` para casos de uso, cache e Outbox.
5. `src/CloudOpsDesk.Infrastructure/Persistence/CloudOpsDeskDbContext.cs` para EF mappings, indices e auditoria.
6. `database/sql/001-operational-tuning.sql` para SQL Server, trigger, procedure e tuning.
7. `src/CloudOpsDesk.Infrastructure/Messaging/OutboxProcessor.cs` para retry, backoff e dead-letter.
8. `web/src/App.tsx` para React/TypeScript consumindo API protegida.
9. `.github/workflows/ci.yml` e `azure-pipelines.yml` para DevOps.

## Perguntas Que Voce Consegue Responder

**Por que usar Outbox em vez de publicar direto no RabbitMQ?**
Porque o evento precisa acompanhar a transacao de negocio. Eu gravo ticket e evento no SQL na mesma transacao e deixo o Worker publicar depois, com retry e rastreabilidade.

**Onde esta a seguranca?**
A API emite JWT demo, valida assinatura, issuer, audience e expiracao. Os endpoints usam policies por role (`Admin`, `Agent`, `Viewer`) e a rota de tenant e comparada com a claim `tenant_slug`.

**Onde esta a performance?**
A listagem de tickets tem filtros, paginacao e ordenacao no backend. O dashboard usa cache distribuido com Redis e os scripts SQL trazem indices de cobertura, filtered indexes, procedure e trigger.

**Como voce tratou integracoes duplicadas?**
Na criacao do ticket existe `idempotencyKey`. Se o mesmo webhook for reenviado, a API retorna o ticket existente e nao duplica nem o ticket nem a mensagem de Outbox.

**Como voce observa problema em producao?**
Cada request pode receber `X-Correlation-ID`. Esse valor entra nos logs e traces. A API e o Worker exportam telemetria via OpenTelemetry para o Jaeger.

**Como evoluiria para Azure?**
Eu publicaria API e Worker em Azure Container Apps, SQL em Azure SQL, Redis em Azure Cache for Redis, RabbitMQ como broker gerenciado ou container dedicado, secrets no Key Vault e pipeline no Azure DevOps.

**Onde entra .NET Framework?**
O projeto e moderno .NET, mas `docs/net-framework-modernization.md` explica como eu isolaria integracoes legadas em .NET Framework para modernizar gradualmente sem travar novas entregas em .NET Core.
