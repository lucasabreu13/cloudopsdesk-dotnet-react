using CloudOpsDesk.Application.Common;
using CloudOpsDesk.Application.Abstractions;
using CloudOpsDesk.Application.Tickets;
using CloudOpsDesk.Domain.Entities;
using CloudOpsDesk.Domain.Enums;
using CloudOpsDesk.Infrastructure.Persistence;
using CloudOpsDesk.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CloudOpsDesk.Application.Tests;

public sealed class TicketServiceTests
{
    [Fact]
    public async Task CreateAsync_persists_ticket_and_outbox_event()
    {
        await using var dbContext = await CreateDbContext();
        dbContext.Tenants.Add(new Tenant("Quality Squad", "quality-squad"));
        await dbContext.SaveChangesAsync();

        var service = CreateService(dbContext);

        var result = await service.CreateAsync(
            "quality-squad",
            new CreateTicketRequest(
                "API REST retornando 500",
                "Endpoint de pedidos falha quando payload chega sem metadata opcional.",
                TicketPriority.High,
                TicketSource.Api,
                "qa@example.com",
                DateTimeOffset.UtcNow.AddHours(8)),
            CancellationToken.None);

        var created = result.Ticket;
        result.Created.Should().BeTrue();
        created.Status.Should().Be(TicketStatus.Open);
        created.Timeline.Should().ContainSingle(entry => entry.Action == "Ticket aberto");
        dbContext.OutboxMessages.Should().ContainSingle(message => message.Type == "TicketOpenedIntegrationEvent");
    }

    [Fact]
    public async Task CreateAsync_with_same_idempotency_key_returns_existing_ticket()
    {
        await using var dbContext = await CreateDbContext();
        dbContext.Tenants.Add(new Tenant("Quality Squad", "quality-squad"));
        await dbContext.SaveChangesAsync();

        var service = CreateService(dbContext);
        var request = new CreateTicketRequest(
            "Webhook duplicado",
            "A mesma integracao enviou o evento duas vezes.",
            TicketPriority.High,
            TicketSource.Api,
            "integracao@example.com",
            DateTimeOffset.UtcNow.AddHours(4),
            "pedido-4291");

        var firstResult = await service.CreateAsync("quality-squad", request, CancellationToken.None);
        dbContext.ChangeTracker.Clear();

        var secondResult = await service.CreateAsync("quality-squad", request, CancellationToken.None);

        firstResult.Created.Should().BeTrue();
        secondResult.Created.Should().BeFalse();
        secondResult.Ticket.Id.Should().Be(firstResult.Ticket.Id);
        dbContext.ServiceTickets.Should().ContainSingle(ticket => ticket.IdempotencyKey == "pedido-4291");
        dbContext.OutboxMessages.Should().ContainSingle(message => message.Type == "TicketOpenedIntegrationEvent");
    }

    [Fact]
    public async Task ResolveAsync_records_resolution_and_second_outbox_event()
    {
        await using var dbContext = await CreateDbContext();
        dbContext.Tenants.Add(new Tenant("Quality Squad", "quality-squad"));
        await dbContext.SaveChangesAsync();

        var service = CreateService(dbContext);
        var created = await service.CreateAsync(
            "quality-squad",
            new CreateTicketRequest(
                "Webhook sem idempotencia",
                "Eventos duplicados precisam ser ignorados pelo backend.",
                TicketPriority.Critical,
                TicketSource.Monitoring,
                "ops@example.com",
                DateTimeOffset.UtcNow.AddHours(2)),
            CancellationToken.None);
        dbContext.ChangeTracker.Clear();

        var resolved = await service.ResolveAsync(
            "quality-squad",
            created.Ticket.Id,
            new ResolveTicketRequest("Lucas Abreu", "Chave de idempotencia criada e coberta por teste."),
            CancellationToken.None);

        resolved.Status.Should().Be(TicketStatus.Resolved);
        resolved.ResolvedAt.Should().NotBeNull();
        dbContext.OutboxMessages.Should().HaveCount(2);
        dbContext.AuditEvents.Should().NotBeEmpty();
    }

    private static async Task<CloudOpsDeskDbContext> CreateDbContext()
    {
        var connection = new SqliteConnection("Filename=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<CloudOpsDeskDbContext>()
            .UseSqlite(connection)
            .Options;

        var dbContext = new CloudOpsDeskDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        return dbContext;
    }

    private static TicketService CreateService(CloudOpsDeskDbContext dbContext)
    {
        return new TicketService(
            new TenantRepository(dbContext),
            new TicketRepository(dbContext),
            new OutboxRepository(dbContext),
            new TestDashboardCache(),
            dbContext,
            new SystemClock());
    }

    private sealed class TestDashboardCache : IDashboardCache
    {
        private readonly Dictionary<string, DashboardResponse> _dashboards = new(StringComparer.OrdinalIgnoreCase);

        public Task<DashboardResponse?> GetAsync(string tenantSlug, CancellationToken cancellationToken)
        {
            _dashboards.TryGetValue(tenantSlug, out var dashboard);

            return Task.FromResult(dashboard);
        }

        public Task SetAsync(string tenantSlug, DashboardResponse dashboard, CancellationToken cancellationToken)
        {
            _dashboards[tenantSlug] = dashboard;

            return Task.CompletedTask;
        }

        public Task RemoveAsync(string tenantSlug, CancellationToken cancellationToken)
        {
            _dashboards.Remove(tenantSlug);

            return Task.CompletedTask;
        }
    }
}
