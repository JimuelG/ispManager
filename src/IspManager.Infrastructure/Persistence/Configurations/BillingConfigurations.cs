using IspManager.Domain.Billing;
using IspManager.Domain.Customers;
using IspManager.Domain.Payments;
using IspManager.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IspManager.Infrastructure.Persistence.Configurations;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_invoices_kind", SqlRules.OneOf<InvoiceKind>("kind"));
            table.HasCheckConstraint("ck_invoices_total", "total >= 0");
            table.HasCheckConstraint(
                "ck_invoices_period",
                "(kind = 'Recurring' AND period_start IS NOT NULL AND period_end IS NOT NULL "
                + "AND period_end >= period_start) "
                + "OR (kind <> 'Recurring' AND period_start IS NULL AND period_end IS NULL)");
            table.HasCheckConstraint("ck_invoices_void", "(voided_at_utc IS NULL) = (void_reason IS NULL)");
        });

        builder.Property(i => i.Number).HasMaxLength(Invoice.NumberMaxLength);
        builder.Property(i => i.VoidReason).HasMaxLength(Invoice.ReasonMaxLength);

        builder.HasIndex(i => i.Number).IsUnique();
        builder.HasIndex(i => i.DueDate);

        builder.HasIndex(i => i.CustomerId);
        builder.HasIndex(i => new { i.CustomerId, i.PeriodStart })
            .IsUnique()
            .HasFilter("kind = 'Recurring' AND voided_at_utc IS NULL")
            .HasDatabaseName("ux_invoices_live_period");

        builder.HasOne<Customer>().WithMany().HasForeignKey(i => i.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(i => i.Lines).WithOne().HasForeignKey(line => line.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}
internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("invoice_lines", table =>
        {
            table.HasCheckConstraint("ck_invoice_lines_type", SqlRules.OneOf<InvoiceLineType>("type"));
            table.HasCheckConstraint(
                "ck_invoice_lines_amount", "amount > 0 OR (type = 'Adjustment' AND amount <> 0)");
            table.HasCheckConstraint(
                "ck_invoice_lines_subscription",
                "type <> 'Subscription' OR (plan_id IS NOT NULL AND monthly_rate IS NOT NULL "
                + "AND from_date IS NOT NULL AND to_date IS NOT NULL "
                + "AND days_billed IS NOT NULL AND days_in_cycle IS NOT NULL)");
        });

        builder.Property(line => line.Description).HasMaxLength(InvoiceLine.DescriptionMaxLength);
        builder.HasOne<Plan>().WithMany().HasForeignKey(line => line.PlanId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_payments_method", SqlRules.OneOf<PaymentMethod>("method"));
            table.HasCheckConstraint("ck_payments_status", SqlRules.OneOf<PaymentStatus>("status"));
            table.HasCheckConstraint(
                "ck_payments_amounts", "amount > 0 AND allocated_amount >= 0 AND allocated_amount <= amount");
            table.HasCheckConstraint("ck_payments_reference", "method = 'Cash' OR reference_key IS NOT NULL");
            table.HasCheckConstraint(
                "ck_payments_receipt", "(status IN ('Verified', 'Voided')) = (receipt_number IS NOT NULL)");
        });

        builder.Property(p => p.ReferenceNumber).HasMaxLength(Payment.ReferenceMaxLength);
        builder.Property(p => p.ReferenceKey).HasMaxLength(Payment.ReferenceMaxLength);
        builder.Property(p => p.ReceiptNumber).HasMaxLength(Payment.ReceiptNumberMaxLength);
        builder.Property(p => p.StatusReason).HasMaxLength(Payment.ReasonMaxLength);
        builder.Property(p => p.ProofImagePath).HasMaxLength(Payment.ProofPathMaxLength);

        builder.HasIndex(p => p.ReceiptNumber).IsUnique();
        builder.HasIndex(p => p.PaidOn);
        builder.HasIndex(p => p.Status);
        builder.HasIndex(p => new { p.Method, p.ReferenceKey })
            .IsUnique()
            .HasFilter("reference_key IS NOT NULL AND status IN ('Pending', 'Verified')")
            .HasDatabaseName("ux_payments_live_reference");

        builder.HasOne<Customer>().WithMany().HasForeignKey(p => p.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(p => p.VerifiedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(p => p.Allocations).WithOne().HasForeignKey(a => a.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentAllocationConfiguration : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> builder)
    {
        builder.ToTable("payment_allocations", table =>
            table.HasCheckConstraint("ck_payment_allocations_amount", "amount > 0"));
        builder.HasOne<Invoice>().WithMany().HasForeignKey(a => a.InvoiceId).OnDelete(DeleteBehavior.Restrict);
    }
}