using IspManager.Domain.Auditing;
using IspManager.Domain.Customers;
using IspManager.Domain.Network;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System.Data;

namespace IspManager.Infrastructure.Persistence.Configurations;

internal sealed class RouterCommandConfiguration : IEntityTypeConfiguration<RouterCommand>
{
    public void Configure(EntityTypeBuilder<RouterCommand> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_router_commands_type", SqlRules.OneOf<RouterCommandType>("type"));
            table.HasCheckConstraint("ck_router_commands_status", SqlRules.OneOf<RouterCommandStatus>("status"));
        });

        builder.Property(c => c.Error).HasMaxLength(RouterCommand.ErrorMaxLength);
        builder.HasIndex(c => c.Status);
        builder.HasIndex(c => c.CustomerId);

        builder.HasIndex(c => c.CustomerId, "ux_router_commands_one_queued").IsUnique().HasFilter("status = 'Queued'").HasDatabaseName("ux_router_commands_one_queued");
        builder.HasOne<Customer>().WithMany().HasForeignKey(c => c.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ConnectivityStateConfiguration : IEntityTypeConfiguration<ConnectivityState>
{
    public void Configure(EntityTypeBuilder<ConnectivityState> builder)
    {
        builder.ToTable(table =>
            table.HasCheckConstraint("ck_connectivity_states_status", SqlRules.OneOf<ConnectivityStatus>("status")));

        builder.HasIndex(s => s.CustomerId).IsUnique();
        builder.HasOne<Customer>().WithMany().HasForeignKey(s => s.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ConnectivityEnventConfiguration : IEntityTypeConfiguration<ConnectivityEvent>
{
    public void Configure(EntityTypeBuilder<ConnectivityEvent> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_connectivity_events_status", SqlRules.OneOf<ConnectivityStatus>("status")));

        builder.HasIndex(e => new { e.CustomerId, e.OccurredAtUtc });
        builder.HasOne<Customer>().WithMany().HasForeignKey(e => e.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_audit_entries_action", SqlRules.OneOf<AuditAction>("action")));

        builder.Property(a => a.EntityName).HasMaxLength(AuditEntry.EntityNameMaxLength);
        builder.Property(a => a.EntityId).HasMaxLength(AuditEntry.EntityIdMaxLength);
        builder.Property(a => a.OldValues).HasColumnType("jsonb");
        builder.Property(a => a.NewValues).HasColumnType("jsonb");

        builder.HasIndex(a => new { a.EntityName, a.EntityId });
        builder.HasIndex(a => a.CreatedAtUtc);
    }
}