using System.Text.Json;
using CloudOpsDesk.Application.Abstractions;
using CloudOpsDesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace CloudOpsDesk.Infrastructure.Persistence;

public sealed class CloudOpsDeskDbContext(DbContextOptions<CloudOpsDeskDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<ServiceTicket> ServiceTickets => Set<ServiceTicket>();
    public DbSet<TicketTimelineEntry> TicketTimelineEntries => Set<TicketTimelineEntry>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>(builder =>
        {
            builder.ToTable("Tenants");
            builder.HasKey(tenant => tenant.Id);
            builder.Property(tenant => tenant.Id).ValueGeneratedNever();
            builder.Property(tenant => tenant.Name).HasMaxLength(160).IsRequired();
            builder.Property(tenant => tenant.Slug).HasMaxLength(80).IsRequired();
            builder.HasIndex(tenant => tenant.Slug).IsUnique();
            builder.Metadata.FindNavigation(nameof(Tenant.Tickets))?.SetPropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<ServiceTicket>(builder =>
        {
            builder.ToTable("ServiceTickets");
            builder.HasKey(ticket => ticket.Id);
            builder.Property(ticket => ticket.Id).ValueGeneratedNever();
            builder.Property(ticket => ticket.Title).HasMaxLength(180).IsRequired();
            builder.Property(ticket => ticket.Description).HasMaxLength(4000).IsRequired();
            builder.Property(ticket => ticket.Priority).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(ticket => ticket.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(ticket => ticket.Source).HasConversion<string>().HasMaxLength(32).IsRequired();
            builder.Property(ticket => ticket.RequesterEmail).HasMaxLength(240).IsRequired();
            builder.Property(ticket => ticket.IdempotencyKey).HasMaxLength(120);
            builder.Property(ticket => ticket.AssignedTo).HasMaxLength(120);
            builder.HasIndex(ticket => new { ticket.TenantId, ticket.Status, ticket.Priority });
            builder.HasIndex(ticket => new { ticket.TenantId, ticket.CreatedAt });
            builder
                .HasIndex(ticket => new { ticket.TenantId, ticket.IdempotencyKey })
                .HasFilter("[IdempotencyKey] IS NOT NULL")
                .IsUnique();
            builder
                .HasOne(ticket => ticket.Tenant)
                .WithMany(nameof(Tenant.Tickets))
                .HasForeignKey(ticket => ticket.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
            builder
                .HasMany(ticket => ticket.Timeline)
                .WithOne(entry => entry.Ticket)
                .HasForeignKey(entry => entry.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            builder.Metadata.FindNavigation(nameof(ServiceTicket.Timeline))?.SetPropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<TicketTimelineEntry>(builder =>
        {
            builder.ToTable("TicketTimelineEntries");
            builder.HasKey(entry => entry.Id);
            builder.Property(entry => entry.Id).ValueGeneratedNever();
            builder.Property(entry => entry.Action).HasMaxLength(120).IsRequired();
            builder.Property(entry => entry.Actor).HasMaxLength(120).IsRequired();
            builder.Property(entry => entry.Note).HasMaxLength(1000).IsRequired();
            builder.HasIndex(entry => new { entry.TicketId, entry.CreatedAt });
        });

        modelBuilder.Entity<OutboxMessage>(builder =>
        {
            builder.ToTable("OutboxMessages");
            builder.HasKey(message => message.Id);
            builder.Property(message => message.Id).ValueGeneratedNever();
            builder.Property(message => message.Type).HasMaxLength(240).IsRequired();
            builder.Property(message => message.Payload).IsRequired();
            builder.Property(message => message.CorrelationId).HasMaxLength(64).IsRequired();
            builder.Property(message => message.LastError).HasMaxLength(1000);
            builder.HasIndex(message => new { message.ProcessedAt, message.OccurredAt });
            builder.HasIndex(message => new { message.DeadLetteredAt, message.NextAttemptAt, message.OccurredAt });
        });

        modelBuilder.Entity<AuditEvent>(builder =>
        {
            builder.ToTable("AuditEvents");
            builder.HasKey(audit => audit.Id);
            builder.Property(audit => audit.Id).ValueGeneratedNever();
            builder.Property(audit => audit.EntityName).HasMaxLength(120).IsRequired();
            builder.Property(audit => audit.EntityId).HasMaxLength(80).IsRequired();
            builder.Property(audit => audit.Operation).HasMaxLength(40).IsRequired();
            builder.Property(audit => audit.ChangedBy).HasMaxLength(120).IsRequired();
            builder.Property(audit => audit.ChangeSet).IsRequired();
            builder.HasIndex(audit => new { audit.EntityName, audit.EntityId, audit.CreatedAt });
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        AddAuditEvents();

        return base.SaveChangesAsync(cancellationToken);
    }

    private void AddAuditEvents()
    {
        var ticketEntries = ChangeTracker
            .Entries<ServiceTicket>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified)
            .ToList();

        foreach (var entry in ticketEntries)
        {
            AuditEvents.Add(new AuditEvent(
                nameof(ServiceTicket),
                entry.Entity.Id.ToString(),
                entry.State.ToString(),
                entry.Entity.AssignedTo ?? "system",
                JsonSerializer.Serialize(CreateChangeSet(entry))));
        }
    }

    private static object CreateChangeSet(EntityEntry<ServiceTicket> entry)
    {
        return new
        {
            entry.Entity.Status,
            entry.Entity.Priority,
            entry.Entity.AssignedTo,
            entry.Entity.UpdatedAt
        };
    }
}
