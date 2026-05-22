# AI / Copilot Usage Notes

This file is here to show responsible use of AI in development.

## Good prompts for this project

```text
Review TicketService for transactional consistency. Focus on outbox behavior, tenant isolation and exception paths.
```

```text
Generate xUnit tests for status transitions in ServiceTicket. Avoid testing implementation details; focus on observable behavior.
```

```text
Suggest SQL Server indexes for this query shape:
TenantId equality, Status/Priority filters, UpdatedAt desc ordering, includes Title/RequesterEmail/AssignedTo.
Explain write overhead tradeoffs.
```

```text
Review this Azure DevOps pipeline for missing restore/build/test separation and artifact publication.
```

## Rules used

- AI suggestions must be reviewed before commit.
- Tests and local builds are required before accepting generated code.
- Secrets, real customer data and credentials are never pasted into prompts.
- Generated SQL must be checked against actual execution plans before production use.
