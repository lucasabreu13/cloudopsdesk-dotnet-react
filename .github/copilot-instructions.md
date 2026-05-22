# Copilot Instructions

You are working on CloudOpsDesk, a portfolio-grade .NET + React system.

Priorities:

- Preserve tenant isolation in every query.
- Keep business rules in `CloudOpsDesk.Application` and domain entities, not controllers.
- Do not publish integration events directly from controllers; use the outbox flow.
- Prefer SQL Server-aware query shapes and indexes for hot dashboard paths.
- Add or update tests when changing ticket state transitions, repository queries or API contracts.
- Keep React components typed and avoid hardcoded API URLs outside `VITE_API_BASE_URL`.
- Never commit secrets or real customer data.
