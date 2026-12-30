using IspManager.Domain.Customers;
using IspManager.Domain.Network;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IspManager.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConifigurations : IEntityTypeConfiguration<Customer>
{
    private const int MobileLength = 11;
    private const int IpAddressLength = 15;
    private const int MacAddressLength = 17;
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_customers_status", SqlRules.OneOf<ServiceStatus>("status"));
            table.HasCheckConstraint("ck_customers_billing_day", "billing_day BETWEEN 1 AND 31");
            table.HasCheckConstraint(
                "ck_customers_activation", "(activated_on IS NULL) = (billing_day IS NULL)");
            table.HasCheckConstraint(
                "ck_customers_gps", "(address_latitude IS NULL) = (address_longitude IS NULL)");
            table.HasCheckConstraint(
                "ck_customers_network",
                "(network_connection_type = 'Pppoe' AND network_pppoe_username IS NOT NULL "
                + "AND network_pppoe_password_encrypted IS NOT NULL) "
                + "OR (network_connection_type = 'StaticIp' AND network_ip_address IS NOT NULL)");
        });

        builder.Property(c => c.AccountNumber).HasMaxLength(Customer.AccountNumberMaxLength);
        builder.Property(c => c.FullName).HasMaxLength(Customer.FullNameMaxLength).UseCollation(SqlRules.NameCollation);
        builder.Property(c => c.PrimaryMobile).HasMaxLength(MobileLength);
        builder.Property(c => c.SecondaryMobile).HasMaxLength(MobileLength);
        builder.Property(c => c.Email).HasMaxLength(ContactFormats.EmailMaxLength);
        builder.Property(c => c.StatusReason).HasMaxLength(Customer.ReasonMaxLength);

        builder.HasIndex(c => c.AccountNumber).IsUnique();
        builder.HasIndex(c => c.FullName);
        builder.HasIndex(c => c.Status);

        builder.HasOne<Plan>().WithMany().HasForeignKey(c => c.PlanId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ServiceArea>().WithMany().HasForeignKey(c => c.ServiceAreaId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(c => c.History).WithOne().HasForeignKey(entry => entry.CustomerId).OnDelete(DeleteBehavior.Restrict);

        builder.OwnsOne(c => c.Address, ConfigureAddress);
        builder.OwnsOne(c => c.Network, ConfigureNetwork);
        builder.Navigation(c => c.Address).IsRequired();
        builder.Navigation(c => c.Network).IsRequired();
    }

    private static void ConfigureAddress(OwnedNavigationBuilder<Customer, Address> address)
    {
        address.Property(a => a.Line).HasColumnName("address_line").HasMaxLength(Address.LineMaxLength);
        address.Property(a => a.Barangay).HasColumnName("address_barangay").HasMaxLength(Address.PlaceNameMaxLength);
        address.Property(a => a.City).HasColumnName("address_city").HasMaxLength(Address.PlaceNameMaxLength);
        address.Property(a => a.Province).HasColumnName("address_province").HasMaxLength(Address.PlaceNameMaxLength);
        address.Property(a => a.Latitude).HasColumnName("address_latitude").HasPrecision(9, 6);
        address.Property(a => a.Longitude).HasColumnName("address_longitude").HasPrecision(9, 6);
    }

    private static void ConfigureNetwork(OwnedNavigationBuilder<Customer, NetworkIdentity> network)
    {
        network.Property(n => n.ConnectionType).HasColumnName("network_connection_type");
        network.Property(n => n.PppoeUsername).HasColumnName("network_pppoe_username").HasMaxLength(NetworkIdentity.PppoeUsernameMaxLength);
        network.Property(n => n.PppoePasswordEncrypted).HasColumnName("network_pppoe_password_encrypted").HasMaxLength(NetworkIdentity.EncryptedPasswordMaxLength);
        network.Property(n => n.IpAddress).HasColumnName("network_ip_address").HasMaxLength(IpAddressLength);
        network.Property(n => n.CpeIpAddress).HasColumnName("network_cpe_ip_address").HasMaxLength(IpAddressLength);
        network.Property(n => n.MacAddress).HasColumnName("network_mac_address").HasMaxLength(MacAddressLength);
        network.Property(n => n.RouterName).HasColumnName("network_router_name").HasMaxLength(NetworkIdentity.RouterNameMaxLength);

        network.HasIndex(n => n.PppoeUsername).IsUnique();
    }
}

internal sealed class CustomerHistoryEntryConfiguration : IEntityTypeConfiguration<CustomerHistoryEntry>
{
    public void Configure(EntityTypeBuilder<CustomerHistoryEntry> builder)
    {
        builder.ToTable("customer_history", table => table.HasCheckConstraint(
            "ck_customer_history_status", SqlRules.OneOf<ServiceStatus>("status")));

        builder.Property(entry => entry.Reason).HasMaxLength(Customer.ReasonMaxLength);
        builder.HasIndex(entry => new { entry.CustomerId, entry.Sequence }).IsUnique();
        builder.HasOne<Plan>().WithMany().HasForeignKey(entry => entry.PlanId).OnDelete(DeleteBehavior.Restrict);
    }
}