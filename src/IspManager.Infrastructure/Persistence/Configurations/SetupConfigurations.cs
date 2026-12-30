using IspManager.Domain.Customers;
using IspManager.Domain.Numbering;
using IspManager.Domain.Settings;
using IspManager.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IspManager.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint("ck_users_role", SqlRules.OneOf<UserRole>("role")));

        builder.Property(user => user.Username).HasMaxLength(User.UsernameMaxLength);
        builder.Property(user => user.FullName)
            .HasMaxLength(User.FullnameMaxLength)
            .UseCollation(SqlRules.NameCollation);
        builder.Property(user => user.PasswordHash).HasMaxLength(User.PasswordHashMaxLength);

        builder.HasIndex(user => user.Username).IsUnique();
    }
}

internal sealed class SystemSettingsConfiguration : IEntityTypeConfiguration<SystemSettings>
{
    public void Configure(EntityTypeBuilder<SystemSettings> builder)
    {
        builder.Property(settings => settings.Id).ValueGeneratedNever();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_system_settings_single_row", "id = 1");
            table.HasCheckConstraint(
                "ck_system_settings_auto_suspend",
                "NOT auto_suspend_enabled OR grace_period_days IS NOT NULL");
        });
    }
}

internal sealed class DocumentCounterConfiguration : IEntityTypeConfiguration<DocumentCounter>
{
    public void Configure(EntityTypeBuilder<DocumentCounter> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_document_counters_type", SqlRules.OneOf<DocumentType>("type"));
            table.HasCheckConstraint("ck_document_counters_numbers", "next_number >= 1 AND issued_count >= 0");
        });

        builder.Property(counter => counter.Prefix).HasMaxLength(DocumentCounter.PrefixMaxLength);
        builder.HasIndex(counter => counter.Type).IsUnique();
    }
}

internal sealed class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_plans_values", "download_mbps > 0 AND upload_mbps > 0 AND monthly_rate > 0"));

        builder.Property(plan => plan.Name)
            .HasMaxLength(Plan.NameMaxLength)
            .UseCollation(SqlRules.NameCollation);
        builder.Property(plan => plan.RouterProfile).HasMaxLength(Plan.RouterProfileMaxLength);

        builder.HasIndex(plan => plan.Name).IsUnique();
    }
}

internal sealed class ServiceAreaConfiguration : IEntityTypeConfiguration<ServiceArea>
{
    public void Configure(EntityTypeBuilder<ServiceArea> builder)
    {
        builder.Property(area => area.Name)
            .HasMaxLength(ServiceArea.NameMaxLength)
            .UseCollation(SqlRules.NameCollation);

        builder.HasIndex(area => area.Name).IsUnique();
    }
}