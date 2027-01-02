using IspManager.Domain.Inventory;
using IspManager.Domain.Numbering;
using IspManager.Domain.Settings;
using IspManager.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IspManager.Infrastructure.Persistence.Seeding;

/// <summary>The rows a new installation needs. Called once, from the SeedInitialData migration.</summary>
internal static class InitialData
{
    private const string PasswordVariable = "ISPMANAGER_ADMIN_PASSWORD";
    private const string TemporaryPassword = "ChangeMe-2026";

    public static void Insert(MigrationBuilder migrationBuilder)
    {
        var now = DateTime.UtcNow;

        InsertSettings(migrationBuilder, now);
        InsertCounters(migrationBuilder, now);
        InsertWarehouse(migrationBuilder, now);
        InsertAdmin(migrationBuilder, now);

        // Seeded rows use small Ids, so make HiLo start well above them.
        migrationBuilder.Sql(
            "SELECT setval('entity_ids', GREATEST(1000, (SELECT last_value FROM entity_ids)));");
    }

    public static void Remove(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(table: "users", keyColumn: "id", keyValue: 1);
        migrationBuilder.DeleteData(table: "stock_locations", keyColumn: "id", keyValue: 1);
        migrationBuilder.DeleteData(table: "system_settings", keyColumn: "id", keyValue: 1);

        for (var id = 1; id <= DocumentCounter.CreateDefaults().Count; id++)
        {
            migrationBuilder.DeleteData(table: "document_counters", keyColumn: "id", keyValue: id);
        }
    }

    private static void InsertSettings(MigrationBuilder migrationBuilder, DateTime now)
    {
        var settings = SystemSettings.CreateDefault();

        migrationBuilder.InsertData(
            table: "system_settings",
            columns: new[]
            {
                "id", "invoice_lead_days", "due_offset_days", "auto_suspend_enabled",
                "connectivity_stale_minutes", "max_failed_sign_in_attempts", "lockout_minutes",
                "inactivity_timeout_minutes", "minimum_password_length", "created_at_utc",
            },
            values: new object[]
            {
                1, settings.InvoiceLeadDays, settings.DueOffsetDays, settings.AutoSuspendEnabled,
                settings.ConnectivityStaleMinutes, settings.MaxFailedSignInAttempts, settings.LockoutMinutes,
                settings.InactivityTimeoutMinutes, settings.MinimumPasswordLength, now,
            });
    }

    private static void InsertCounters(MigrationBuilder migrationBuilder, DateTime now)
    {
        var id = 1;

        foreach (var counter in DocumentCounter.CreateDefaults())
        {
            migrationBuilder.InsertData(
                table: "document_counters",
                columns: new[]
                {
                    "id", "type", "prefix", "padding", "next_number", "issued_count", "created_at_utc",
                },
                values: new object[]
                {
                    id++, counter.Type.ToString(), counter.Prefix, counter.Padding, counter.NextNumber,
                    counter.IssuedCount, now,
                });
        }
    }

    private static void InsertWarehouse(MigrationBuilder migrationBuilder, DateTime now)
    {
        var warehouse = StockLocation.MainWarehouse("Main warehouse");

        migrationBuilder.InsertData(
            table: "stock_locations",
            columns: new[] { "id", "name", "is_active", "created_at_utc" },
            values: new object[] { 1, warehouse.Name, warehouse.IsActive, now });
    }

    private static void InsertAdmin(MigrationBuilder migrationBuilder, DateTime now)
    {
        var password = Environment.GetEnvironmentVariable(PasswordVariable) ?? TemporaryPassword;

        // The default hasher does not use the user argument.
        var hash = new PasswordHasher<User>().HashPassword(null!, password);
        var admin = User.Create("admin", "Administrator", UserRole.Admin, hash);

        migrationBuilder.InsertData(
            table: "users",
            columns: new[]
            {
                "id", "username", "full_name", "password_hash", "role", "is_active",
                "failed_sign_in_count", "must_change_password", "created_at_utc",
            },
            values: new object[]
            {
                1, admin.Username, admin.FullName, admin.PasswordHash, admin.Role.ToString(), admin.IsActive,
                0, true, now,
            });
    }
}