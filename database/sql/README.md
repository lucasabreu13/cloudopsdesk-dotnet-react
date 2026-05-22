# SQL Server assets

This folder intentionally keeps hand-written SQL next to EF Core persistence to demonstrate:

- filtered and covering indexes for ticket search and outbox dispatch;
- a stored procedure for operational dashboard metrics;
- a trigger that records status transitions into an audit table;
- query-shape awareness for tuning discussions.

The API can create the demo schema automatically. After the first run, execute:

```sql
:r database/sql/001-operational-tuning.sql
```

For interviews, use `dbo.usp_GetTenantTicketMetrics` to explain how the same dashboard can move from EF-generated queries to a tuned read model when volume grows.
