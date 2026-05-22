using CloudOpsDesk.Domain.Entities;
using CloudOpsDesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CloudOpsDesk.Infrastructure.Persistence;

public static class SeedData
{
    public static async Task EnsureSeededAsync(CloudOpsDeskDbContext dbContext, CancellationToken cancellationToken)
    {
        if (dbContext.Database.IsRelational() && dbContext.Database.GetMigrations().Any())
        {
            await dbContext.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync(cancellationToken);
        }

        if (await dbContext.Tenants.AnyAsync(cancellationToken))
        {
            return;
        }

        var retail = new Tenant("Retail Cloud Operations", "retail-cloud");
        var fintech = new Tenant("Fintech Payments Squad", "fintech-payments");

        var paymentIncident = new ServiceTicket(
            fintech.Id,
            "API de conciliacao com latencia acima do SLA",
            "Rotina de conciliacao passou de 700ms p95 para 2.1s p95 apos aumento de volume.",
            TicketPriority.Critical,
            TicketSource.Monitoring,
            "ops@fintech.example",
            DateTimeOffset.UtcNow.AddHours(4));
        paymentIncident.Assign("Lucas Abreu");
        paymentIncident.StartWork("Lucas Abreu");

        var catalogTicket = new ServiceTicket(
            retail.Id,
            "Falha intermitente no webhook de pedidos",
            "Pedidos importados via webhook entram duplicados quando o provedor envia retry.",
            TicketPriority.High,
            TicketSource.Api,
            "ecommerce@retail.example",
            DateTimeOffset.UtcNow.AddDays(1));
        catalogTicket.Assign("Lucas Abreu");

        var accessTicket = new ServiceTicket(
            retail.Id,
            "Criar perfil RBAC para auditoria fiscal",
            "Time financeiro precisa visualizar notas e relatorios sem permissao de edicao.",
            TicketPriority.Medium,
            TicketSource.Portal,
            "financeiro@retail.example",
            DateTimeOffset.UtcNow.AddDays(3));

        dbContext.Tenants.AddRange(retail, fintech);
        dbContext.ServiceTickets.AddRange(paymentIncident, catalogTicket, accessTicket);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
