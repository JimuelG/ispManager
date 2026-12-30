using IspManager.Domain.Common;
using IspManager.Domain.Customers;
using IspManager.Infrastructure;
using IspManager.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

namespace IspManager.IntegrationTests.Persistence;

public class SchemaTests
{
    // Only the owner may create tables. The password comes from pgpass.conf.
    private const string OwnerConnectionString = "Host=localhost;Port=5432;Database=isp_manager;Username=isp_owner";

    private static IModel DesignModel()
    {
        using var provider = TestServices.Create();
        using var scope = provider.CreateScope();

        return scope.ServiceProvider.GetRequiredService<AppDbContext>().GetService<IDesignTimeModel>().Model;
    }

    [Fact]
    public void The_customers_table_has_exactly_the_expected_columns()
    {
        string[] expected =
        [
            "id", "account_number", "full_name", "primary_mobile", "secondary_mobile", "email",
            "plan_id", "service_area_id", "status", "status_changed_on", "status_reason",
            "activated_on", "billing_day",
            "address_line", "address_barangay", "address_city", "address_province",
            "address_latitude", "address_longitude",
            "network_connection_type", "network_pppoe_username", "network_pppoe_password_encrypted",
            "network_ip_address", "network_cpe_ip_address", "network_mac_address", "network_router_name",
            "created_at_utc", "created_by_user_id", "updated_at_utc", "updated_by_user_id", "xmin",
        ];

        var table = DesignModel().GetRelationalModel().FindTable("customers", null)!;

        Assert.Equal(expected.Order(), table.Columns.Select(column => column.Name).Order());
    }

    [Fact]
    public void Every_editable_entity_uses_xmin_for_concurrency()
    {
        var auditable = DesignModel().GetEntityTypes()
            .Where(entity => typeof(AuditableEntity).IsAssignableFrom(entity.ClrType))
            .ToList();

        Assert.NotEmpty(auditable);
        Assert.All(auditable, entity =>
        {
            var version = entity.FindProperty(nameof(AuditableEntity.RowVersion))!;
            Assert.True(version.IsConcurrencyToken);
            Assert.Equal("xmin", version.GetColumnName());
        });
    }

    [Fact]
    public void Ids_come_from_a_HiLo_sequence()
    {
        var id = DesignModel().FindEntityType(typeof(Customer))!.FindProperty(nameof(Customer.Id))!;

        Assert.Equal(NpgsqlValueGenerationStrategy.SequenceHiLo, id.GetValueGenerationStrategy());
    }

    [Fact]
    public async Task The_schema_can_be_created_on_PostgreSQL()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var provider = new ServiceCollection()
            .AddInfrastructure(OwnerConnectionString)
            .BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var script = db.Database.GenerateCreateScript();

        // Everything is created in a temporary schema, inside a transaction that is rolled back.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText =
            "CREATE SCHEMA zz_schema_check; SET LOCAL search_path TO zz_schema_check;\n" + script;

        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.RollbackAsync(cancellationToken);
    }
}