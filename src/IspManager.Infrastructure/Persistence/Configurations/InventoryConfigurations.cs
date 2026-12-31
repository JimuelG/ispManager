using IspManager.Domain.Customers;
using IspManager.Domain.Inventory;
using IspManager.Domain.JobOrders;
using IspManager.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IspManager.Infrastructure.Persistence.Configurations;

internal sealed class InventoryConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_inventory_items_kind", SqlRules.OneOf<InventoryItemKind>("kind"));
            table.HasCheckConstraint("ck_inventory_items_reorder", "reorder_level >= 0");
        });

        builder.Property(i => i.Name).HasMaxLength(InventoryItem.NameMaxLength).UseCollation(SqlRules.NameCollation);
        builder.Property(i => i.UnitOfMeasure).HasMaxLength(InventoryItem.UnitMaxLength);
        builder.HasIndex(i => i.Name).IsUnique();
    }
}

internal sealed class StockLocationConfiguration : IEntityTypeConfiguration<StockLocation>
{
    public void Configure(EntityTypeBuilder<StockLocation> builder)
    {
        builder.Property(l => l.Name).HasMaxLength(StockLocation.NameMaxLength).UseCollation(SqlRules.NameCollation);
        builder.HasIndex(l => l.Name).IsUnique();

        builder.HasIndex(l => l.TechnicianUserId).IsUnique().AreNullsDistinct(false).HasDatabaseName("ux_stock_locations_owner");

        builder.HasOne<User>().WithMany().HasForeignKey(l => l.TechnicianUserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SerializedUnitConfiguration : IEntityTypeConfiguration<SerializedUnit>
{
    private const int MacAddressLength = 17;
    public void Configure(EntityTypeBuilder<SerializedUnit> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_serialized_units_state", SqlRules.OneOf<SerializedUnitState>("state"));
            table.HasCheckConstraint("ck_serialized_units_ownership", SqlRules.OneOf<EquipmentOwnership>("ownership"));
            table.HasCheckConstraint(
                "ck_serialized_units_deployed",
                "(state = 'Deployed') = (customer_id IS NOT NULL) "
                + "AND (state = 'Deployed') = (ownership IS NOT NULL)");
            table.HasCheckConstraint(
                "ck_serialized_units_location",
                "(state IN ('InStock', 'Damaged')) = (stock_location_id IS NOT NULL)");
        });

        builder.Property(u => u.SerialNumber).HasMaxLength(SerializedUnit.SerialNumberMaxLength);
        builder.Property(u => u.MacAddress).HasMaxLength(MacAddressLength);
        builder.HasIndex(u => new { u.ItemId, u.SerialNumber }).IsUnique();

        builder.HasOne<InventoryItem>().WithMany().HasForeignKey(u => u.ItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockLocation>().WithMany().HasForeignKey(u => u.StockLocationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Customer>().WithMany().HasForeignKey(u => u.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_stock_movements_type", SqlRules.OneOf<StockMovementType>("type"));
            table.HasCheckConstraint("ck_stock_movements_quantity", "quantity > 0");
            table.HasCheckConstraint(
                "ck_stock_movements_locations", "from_location_id IS NOT NULL OR to_location_id IS NOT NULL");
            table.HasCheckConstraint(
                "ck_stock_movements_notes", "type NOT IN ('Damaged', 'Adjustment') OR notes IS NOT NULL");
        });

        builder.Property(m => m.Notes).HasMaxLength(StockMovement.NotesMaxLength);

        builder.HasOne<InventoryItem>().WithMany().HasForeignKey(m => m.ItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockLocation>().WithMany().HasForeignKey(m => m.FromLocationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockLocation>().WithMany().HasForeignKey(m => m.ToLocationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SerializedUnit>().WithMany().HasForeignKey(m => m.SerializedUnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<JobOrder>().WithMany().HasForeignKey(m => m.JobOrderId).OnDelete(DeleteBehavior.Restrict);
    }
}