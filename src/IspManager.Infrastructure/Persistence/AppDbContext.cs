using IspManager.Domain.Auditing;
using IspManager.Domain.Billing;
using IspManager.Domain.Common;
using IspManager.Domain.Customers;
using IspManager.Domain.Inventory;
using IspManager.Domain.JobOrders;
using IspManager.Domain.Network;
using IspManager.Domain.Numbering;
using IspManager.Domain.Payments;
using IspManager.Domain.Settings;
using IspManager.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace IspManager.Infrastructure.Persistence;
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<SystemSettings> SystemSettings => Set<SystemSettings>();
    public DbSet<DocumentCounter> DocumentCounters => Set<DocumentCounter>();
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<ServiceArea> ServiceAreas => Set<ServiceArea>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<JobOrder> JobOrders => Set<JobOrder>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<StockLocation> StockLocations => Set<StockLocation>();
    public DbSet<SerializedUnit> SerializedUnits => Set<SerializedUnit>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<RouterCommand> RouterCommands => Set<RouterCommand>();
    public DbSet<ConnectivityState> ConnectivityStates => Set<ConnectivityState>();
    public DbSet<ConnectivityEvent> ConnectivityEvents => Set<ConnectivityEvent>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.UseHiLo("entity_ids");

        var auditableTypes = modelBuilder.Model.GetEntityTypes()
            .Select(entityType => entityType.ClrType)
            .Where(type => typeof(AuditableEntity).IsAssignableFrom(type))
            .ToList();

        foreach (var type in auditableTypes)
        {
            modelBuilder.Entity(type)
                .Property(nameof(AuditableEntity.RowVersion))
                .HasColumnName("xmin")
                .HasColumnType("xid")
                .IsRowVersion();
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<decimal>().HavePrecision(12, 2);
    }
}