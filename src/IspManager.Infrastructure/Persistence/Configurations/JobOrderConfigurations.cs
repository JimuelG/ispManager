using IspManager.Domain.Common;
using IspManager.Domain.Customers;
using IspManager.Domain.Inventory;
using IspManager.Domain.JobOrders;
using IspManager.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IspManager.Infrastructure.Persistence.Configurations;

internal sealed class JobOrderConfiguration : IEntityTypeConfiguration<JobOrder>
{
    public void Configure(EntityTypeBuilder<JobOrder> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_job_orders_type", SqlRules.OneOf<JobOrderType>("type"));
            table.HasCheckConstraint("ck_job_orders_status", SqlRules.OneOf<JobOrderStatus>("status"));
            table.HasCheckConstraint("ck_job_orders_priority", SqlRules.OneOf<JobPriority>("priority"));
            table.HasCheckConstraint("ck_job_orders_assigned",
                "status NOT IN ('Assigned', 'InProgress') OR assigned_technician_id IS NOT NULL");
            table.HasCheckConstraint("ck_job_orders_completed", "(status = 'Completed') = (completed_on IS NOT NULL)");
            table.HasCheckConstraint("ck_job_orders_cancelled", "(status = 'Cancelled') = (cancel_reason IS NOT NULL)");
        });

        builder.Property(j => j.Number).HasMaxLength(JobOrder.NumberMaxLength);
        builder.Property(j => j.Description).HasMaxLength(JobOrder.DescriptionMaxLength);
        builder.Property(j => j.Description).HasMaxLength(JobOrder.ReasonMaxLength);

        builder.HasIndex(j => j.Number).IsUnique();
        builder.HasIndex(j => j.Status);
        builder.HasIndex(j => new { j.AssignedTechnicianId, j.Status });

        builder.HasOne<Customer>().WithMany().HasForeignKey(j => j.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(j => j.AssignedTechnicianId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Plan>().WithMany().HasForeignKey(j => j.NewPlanId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ServiceArea>().WithMany().HasForeignKey(j => j.NewServiceAreaId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(j => j.Materials).WithOne().HasForeignKey(m => m.JobOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(j => j.Attachments).WithOne().HasForeignKey(a => a.JobOrderId).OnDelete(DeleteBehavior.Cascade);

        builder.OwnsOne(j => j.NewAddress, address =>
        {
            address.Property(a => a.Line).HasColumnName("new_address_line").HasMaxLength(Address.LineMaxLength);
            address.Property(a => a.Barangay).HasColumnName("new_address_barangay").HasMaxLength(Address.PlaceNameMaxLength);
            address.Property(a => a.City).HasColumnName("new_address_city").HasMaxLength(Address.PlaceNameMaxLength);
            address.Property(a => a.Province).HasColumnName("new_address_provice").HasMaxLength(Address.PlaceNameMaxLength);
            address.Property(a => a.Latitude).HasColumnName("new_address_latitude").HasPrecision(9, 6);
            address.Property(a => a.Longitude).HasColumnName("new_address_longitude").HasPrecision(9, 6);
        });
    }
}

internal sealed class JobOrderMaterialsConfiguration : IEntityTypeConfiguration<JobOrderMaterial>
{
    public void Configure(EntityTypeBuilder<JobOrderMaterial> builder)
    {
        builder.ToTable("job_order_materials", table =>
        {
            table.HasCheckConstraint("ck_job_order_materials_quantity", "quantity > 0");
            table.HasCheckConstraint("ck_job_order_materials_ownership", SqlRules.OneOf<EquipmentOwnership>("ownership"));
        });

        builder.HasIndex(m => new { m.JobOrderId, m.SerializedUnitId }).IsUnique();
        builder.HasOne<InventoryItem>().WithMany().HasForeignKey(m => m.ItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SerializedUnit>().WithMany().HasForeignKey(m => m.SerializedUnitId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StockLocation>().WithMany().HasForeignKey(m => m.SourceLocationId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class JobOrderAttachmentConfiguration : IEntityTypeConfiguration<JobOrderAttachment>
{
    public void Configure(EntityTypeBuilder<JobOrderAttachment> builder)
    {
        builder.ToTable("job_order_attachments");
        builder.Property(a => a.ImagePath).HasMaxLength(ImagePath.MaxLength);
        builder.Property(a => a.Caption).HasMaxLength(JobOrderAttachment.CaptionMaxLength);
    }
}